# SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
# SPDX-License-Identifier: LGPL-3.0-or-later

# Prints eight numbers about the work of the agents in a period, from the transcripts of Claude Code and git log. It writes no file.

import argparse
import json
import re
import subprocess
import sys
from collections import Counter
from concurrent.futures import ProcessPoolExecutor
from dataclasses import dataclass, field
from datetime import date, datetime, time, timedelta, timezone
from pathlib import Path

# USD per million tokens: input, cache write 5 min, cache write 1 h, cache read, output.
# Checked on 2026-12-30 at https://platform.claude.com/docs/en/about-claude/pricing
PRICES = {
    "fable-5-2": (8, 10, 16, 0.20, 40),
    "fable-5-1": (10, 12.5, 20, 0.25, 50),
    "fable-5": (10, 12.5, 20, 1, 50),
    "opus-5-6": (4, 5, 8, 0.20, 20),
    "opus-5-5": (4, 5, 8, 0.20, 20),
    "opus-5": (5, 6.25, 10, 0.50, 25),
    "opus-4-8": (5, 6.25, 10, 0.50, 25),
    "opus-4-7": (5, 6.25, 10, 0.50, 25),
    "opus-4-6": (5, 6.25, 10, 0.50, 25),
    "opus-4-5": (5, 6.25, 10, 0.50, 25),
    "sonnet-5-6": (2, 2.5, 4, 0.10, 10),
    "sonnet-5-5": (2, 2.5, 4, 0.10, 10),
    "sonnet-5": (2, 2.5, 4, 0.20, 10),
    "sonnet-4-6": (3, 3.75, 6, 0.30, 15),
    "haiku-5-5": (0.10, 0.125, 0.20, 0.01, 0.50),
    "haiku-4-5": (1, 1.25, 2, 0.10, 5),
}
LONG_PROMPT_PRICES = {"haiku-5-5": (0.50, 0.625, 1, 0.05, 2.50)}
LONG_PROMPT = 100_000
FAST_MODELS = re.compile(r"fable-5-2|opus-")

LARGE_MAIN_CONTEXT = 500_000
LARGE_STEP_CONTEXT = 150_000
TITLE_LENGTH = 60

WRAPPER = re.compile(r"<(system-reminder|codealta_\w+|pasted_content)\b.*?</\1>|<\?xml.*", re.S)
PARENT = re.compile(rb"Parent session: \W{0,3}[0-9a-f]{8}-")
EXECUTOR_PROMPT = b"You execute one step of a plan"
READ_ONLY_BRIEF = re.compile(r"\W*(you (are a code )?review|review|audit|you audit|read.only|search \d+ of)", re.I)
PHASE_BRIEF = re.compile(r"subsession of phase|\b(do|execute|run) (the )?phases? \d", re.I)
ONE_STEP_PER_PROMPT = re.compile(r"one step (for each|at a time|per)|\bonly step|step [\d.]+ only", re.I)
STEP_BRIEF = re.compile(
    r"\b(do|execute|run)\b[^.\n]{0,40}\bsteps?\b|^\W*step \d|^plan: \S+ step \d|\bsmall step\b|step-brief\.md", re.I)
COMPLEXITY = re.compile(r"\bcomplexity\W{0,12}([1-5])\b", re.I)
STOPPED = re.compile(r"\W*STOPPED\b")
STOP_WORDS = re.compile(r"\bSTOP|blocked|did not commit|not committed|no commit")
AGENT_MESSAGE = re.compile(
    r"\[CodeAlta |Script run-|Message from the CodeAlta|<task-notification|<agent-message|<command-|\[Request interrupted"
    r"|Another Claude session|Base directory for this skill")
SHARED_PART = re.compile(
    r"\bshar(e|ed|ing|able)\b|\bre-?us|\bduplicat(ed|ion|e code)|\bunif(y|ied)\b|\bcommon (part|code|base|control|component)"
    r"|\bsame (component|control|part|code|style|look|mechanism|thing)\b|\balready (have|has|exists?|did)\b"
    r"|\bexisting (one|control|part|component|code)|\bseveral times?\b|\binstead of creating|\b(re)?combin(e|ed|ing)\b"
    r"|\bdon'?t we have\b", re.I)


@dataclass
class Period:
    first: date
    last: date

    def __post_init__(self):
        self.start = local_midnight(self.first)
        self.end = local_midnight(self.last + timedelta(days=1))
        self.start_text = utc_text(self.start)
        self.end_text = utc_text(self.end)

    def holds(self, timestamp):
        return self.start_text <= timestamp < self.end_text


@dataclass
class Answer:
    timestamp: str
    model: str
    tokens: tuple
    fast: bool

    @property
    def context(self):
        return sum(self.tokens[:4])


@dataclass
class Transcript:
    path: Path
    form: str
    agent_type: str = ""
    title: str = ""
    brief: str | None = None
    entrypoint: str = ""
    has_snapshot: bool = False
    has_parent: bool = False
    has_executor_prompt: bool = False
    last_report: str = ""
    last_timestamp: str = ""
    kind: str = ""
    answers: dict = field(default_factory=dict)
    candidates: list = field(default_factory=list)

    @property
    def short_id(self):
        return self.path.stem.removeprefix("agent-")[:8]

    @property
    def day(self):
        return local_day(min(answer.timestamp for answer in self.answers.values()))

    @property
    def context(self):
        return max(answer.context for answer in self.answers.values())

    @property
    def model(self):
        return Counter(answer.model for answer in self.answers.values()).most_common(1)[0][0]

    @property
    def complexity(self):
        match = COMPLEXITY.search(self.brief or "")
        return match.group(1) if match else ""

    @property
    def short_title(self):
        title = self.title or ("(no title)" if self.kind == "main" else self.brief or "(no title)")
        return " ".join(title.split())[:TITLE_LENGTH]


def local_midnight(day):
    return datetime.combine(day, time()).astimezone()


def utc_text(moment):
    return moment.astimezone(timezone.utc).strftime("%Y-%m-%dT%H:%M:%S")


def local_day(timestamp):
    return datetime.fromisoformat(timestamp).astimezone().date().isoformat()


def run_git(*arguments):
    folder = Path(__file__).resolve().parent
    result = subprocess.run(["git", "-C", str(folder), *arguments], capture_output=True, encoding="utf-8", check=True)
    return result.stdout.strip()


def repository_root():
    return Path(run_git("rev-parse", "--path-format=absolute", "--git-common-dir")).parent


def folder_name(text):
    return re.sub(r"[^a-z0-9]", "-", text.lower())


def find_transcripts(root, period):
    projects = Path.home() / ".claude" / "projects"
    main_folder = folder_name(str(root))
    worktree = "worktrees-" + folder_name(root.name) + "-"
    for folder in projects.iterdir():
        name = folder.name.lower()
        if name == main_folder or name.startswith(main_folder + "--claude-worktrees-") or worktree in name:
            sessions = [(path, "session") for path in folder.glob("*.jsonl")]
            agents = [(path, "subagent") for path in folder.glob("*/subagents/**/*.jsonl")]
            yield from (item for item in sessions + agents if item[0].stat().st_mtime >= period.start.timestamp())


def text_of(content):
    if isinstance(content, str):
        return content
    return "\n".join(part.get("text", "") for part in content or [] if isinstance(part, dict) and part.get("type") == "text")


def report_of(content):
    # An agent in a folder subagents gives its report to the tool SubagentHandback.
    for part in content or []:
        if part.get("type") == "tool_use" and part.get("name") == "SubagentHandback":
            return part["input"].get("message", "")
    return text_of(content)


def read_meta(transcript):
    meta_path = transcript.path.with_suffix(".meta.json")
    if meta_path.exists():
        meta = json.loads(meta_path.read_text(encoding="utf-8"))
        transcript.agent_type = meta.get("agentType", "")
        transcript.title = meta.get("description", "")


def read_answer(transcript, entry, period):
    message = entry.get("message") or {}
    model = message.get("model") or ""
    if model == "<synthetic>":
        return
    report = report_of(message.get("content"))
    if report.strip():
        transcript.last_report = report
    timestamp = entry["timestamp"]
    transcript.last_timestamp = max(transcript.last_timestamp, timestamp)
    if period.holds(timestamp):
        usage = message.get("usage") or {}
        transcript.answers[message["id"]] = Answer(timestamp, short_model(model), token_counts(usage), usage.get("speed") == "fast")


def short_model(model):
    return re.sub(r"-\d{8}$", "", model.removeprefix("claude-"))


def token_counts(usage):
    written = usage.get("cache_creation_input_tokens") or 0
    written_1h = (usage.get("cache_creation") or {}).get("ephemeral_1h_input_tokens") or 0
    return (usage.get("input_tokens") or 0, written - written_1h, written_1h,
            usage.get("cache_read_input_tokens") or 0, usage.get("output_tokens") or 0)


def read_message(transcript, entry, line_number, period):
    is_queued = entry["type"] == "attachment"
    message = entry["attachment"] if is_queued else entry
    text = text_of(message.get("prompt") if is_queued else (entry.get("message") or {}).get("content"))
    text = WRAPPER.sub("", text).strip()
    if not text:
        return
    if transcript.brief is None and not is_queued:
        transcript.brief = text
        transcript.entrypoint = entry.get("entrypoint", "")
    if is_typed(entry, message, text) and period.holds(entry["timestamp"]) and SHARED_PART.search(text):
        transcript.candidates.append((entry["timestamp"], line_number, text))


def is_typed(entry, message, text):
    if entry.get("isMeta") or message.get("isMeta") or entry.get("isCompactSummary") or AGENT_MESSAGE.match(text):
        return False
    origin = (message.get("origin") or {}).get("kind")
    return origin == "human" or (origin is None and entry.get("entrypoint") == "sdk-cli")


def read_transcript(path, form, period):
    transcript = Transcript(path, form)
    read_meta(transcript)
    with open(path, "rb") as lines:
        for line_number, line in enumerate(lines, 1):
            if b'"type":"prompt_snapshot"' in line:
                transcript.has_snapshot = True
                transcript.has_parent |= bool(PARENT.search(line))
                transcript.has_executor_prompt |= EXECUTOR_PROMPT in line
            if not re.search(rb'"type":"(assistant|user|queued_command|custom-title|ai-title)"', line):
                continue
            try:
                entry = json.loads(line)
            except ValueError:
                continue
            match entry.get("type"):
                case "assistant":
                    read_answer(transcript, entry, period)
                case "user":
                    read_message(transcript, entry, line_number, period)
                case "attachment" if entry["attachment"].get("type") == "queued_command":
                    read_message(transcript, entry, line_number, period)
                case "custom-title":
                    transcript.title = entry["customTitle"]
                case "ai-title":
                    transcript.title = transcript.title or entry["aiTitle"]
    transcript.kind = kind_of(transcript)
    return transcript


def kind_of(transcript):
    if transcript.agent_type == "cmix-step-executor":
        return "step"
    kind = kind_of_brief(transcript)
    if transcript.form == "subagent" or transcript.has_parent:
        return kind
    if not transcript.has_snapshot and transcript.entrypoint == "sdk-cli" and kind != "other":
        return kind
    return "main"


def kind_of_brief(transcript):
    start = (transcript.brief or "")[:700]
    if READ_ONLY_BRIEF.match(start):
        return "other"
    if PHASE_BRIEF.search(start[:200]) and not ONE_STEP_PER_PROMPT.search(start):
        return "phase"
    if STEP_BRIEF.search(start) or transcript.has_executor_prompt:
        return "step"
    return "other"


def read_all(files, period):
    paths, forms = zip(*files) if files else ((), ())
    with ProcessPoolExecutor() as pool:
        return list(pool.map(read_transcript, paths, forms, [period] * len(paths), chunksize=4))


def keep_each_answer_once(transcripts):
    # A resumed session repeats old answers: the session that ended first keeps them.
    owners = {}
    for transcript in sorted(transcripts, key=lambda item: (item.last_timestamp, str(item.path))):
        for answer_id in list(transcript.answers):
            if answer_id in owners:
                owner = owners[answer_id]
                copy = transcript.answers.pop(answer_id)
                owner.answers[answer_id] = max(owner.answers[answer_id], copy, key=lambda answer: answer.tokens[4])
            else:
                owners[answer_id] = transcript
    return [transcript for transcript in transcripts if transcript.answers]


def cost_of(answer):
    prices = PRICES.get(answer.model)
    if prices is None:
        return None
    if answer.context > LONG_PROMPT:
        prices = LONG_PROMPT_PRICES.get(answer.model, prices)
    factor = 2 if answer.fast and FAST_MODELS.match(answer.model) else 1
    return factor * sum(count * price for count, price in zip(answer.tokens, prices)) / 1_000_000


def count_commits(period):
    times = run_git("log", "--branches", "--no-merges", "--format=%ct").split()
    return sum(period.start.timestamp() <= int(moment) < period.end.timestamp() for moment in times)


def has_gate_table(text, gate):
    return bool(re.search(rf"^\W*{gate} gate\b[^\n]*\n(?:[^|#\n][^\n]*\n|\s*\n)*\|", text, re.I | re.M))


def new_plans(root, period):
    for path in sorted((root / ".alta" / "plans").glob("*.md")):
        text = path.read_text(encoding="utf-8")
        created = re.search(r"^created: (\d{4}-\d\d-\d\d)", text, re.M)
        if created and not path.stem.endswith("-facts") and period.first <= date.fromisoformat(created.group(1)) <= period.last:
            yield path.name, has_gate_table(text, "research") and has_gate_table(text, "review")


def shared_part_messages(sessions):
    seen = set()
    for session in sorted(sessions, key=lambda item: item.last_timestamp):
        for timestamp, line_number, text in session.candidates:
            if session.kind == "main" and text not in seen:
                seen.add(text)
                yield timestamp, session.path, line_number


def share(count, base):
    percent = f" ({100 * count / base:.1f}%)" if base else ""
    return f"{count} of {base}{percent}"


def print_sessions(sessions):
    print("\nDay        Id       Kind  Form     Complexity Model      Context Title")
    for item in sorted(sessions, key=lambda item: (item.day, item.short_id)):
        complexity = item.complexity if item.kind == "step" else ""
        print(f"{item.day} {item.short_id} {item.kind:5} {item.form:8} {complexity or '.':>10} {item.model:10} "
              f"{item.context // 1000:6}k {item.short_title}")


def print_totals(files, sessions, commits, dollars):
    kinds = Counter((item.kind, item.form) for item in sessions)
    main, other = (sum(kinds[kind, form] for form in ("session", "subagent")) for kind in ("main", "other"))
    print(f"Read: {len(files)} files, {len(sessions)} unique sessions, {sum(len(item.answers) for item in sessions)} unique answers")
    print(f"Sessions: main {main}, other {other}")
    for kind in ("phase", "step"):
        print(f"  {kind}: {kinds[kind, 'session']} as sessions of CodeAlta, {kinds[kind, 'subagent']} in the folders subagents")
    print(f"Commits: {commits}")
    print(f"USD in total: {dollars:.2f}")


def print_unknown_models(answers):
    for model, count in Counter(answer.model for answer in answers if cost_of(answer) is None).items():
        print(f"WARNING: no price for the model {model}: {count} answers are not in the USD")


def print_numbers(sessions, root, period, commits, dollars):
    large = [item for item in sessions if item.kind in ("main", "phase")]
    steps = [item for item in sessions if item.kind == "step"]
    opus_steps = [item for item in steps if item.model.startswith("opus")]
    print("\n1. Main and phase sessions over 500k: " + share(sum(item.context > LARGE_MAIN_CONTEXT for item in large), len(large)))
    print("2. USD per commit: " + (f"{dollars / commits:.2f} ({dollars:.2f} for {commits} commits)" if commits else "no commit"))
    print("3. Steps on Opus over 150k: " + share(sum(item.context > LARGE_STEP_CONTEXT for item in opus_steps), len(opus_steps)))
    print_fable_sessions(sessions)
    print("5. Briefs of steps that name the complexity: " + share(sum(bool(item.complexity) for item in steps), len(steps)))
    print_plans(list(new_plans(root, period)))
    print_shared_part_messages(list(shared_part_messages(sessions)))
    print("8. Steps that stop, first word STOPPED: " + share(sum(bool(STOPPED.match(item.last_report)) for item in steps), len(steps)))
    print("   By the text search for the time before the method: "
          + share(sum(bool(STOP_WORDS.search(item.last_report[:1500])) for item in steps), len(steps)))


def print_fable_sessions(sessions):
    fable = [item for item in sessions if any(answer.model.startswith("fable") for answer in item.answers.values())]
    print("4. Sessions and agents that ran on Fable: " + share(len(fable), len(sessions)))
    for item in sorted(fable, key=lambda item: (item.day, item.short_id)):
        print(f"   {item.day} {item.short_id} {item.kind:5} {item.short_title}")


def print_plans(plans):
    if not plans:
        print("6. New plans with the two gate tables: no plan in the period")
        return
    print("6. New plans with the two gate tables: " + share(sum(has_gates for _, has_gates in plans), len(plans)))
    for name, has_gates in plans:
        if not has_gates:
            print(f"   Not both tables: {name}")


def print_shared_part_messages(messages):
    print(f"7. Messages of the owner that can ask for a shared part: {len(messages)} candidates")
    print("   To read one: open the file <session id>*.jsonl in the folder of this repository in ~/.claude/projects, at the line.")
    for timestamp, path, line_number in sorted(messages):
        print(f"   {local_day(timestamp)} {path.stem[:8]} {line_number}")


def read_arguments():
    parser = argparse.ArgumentParser(description="Prints eight numbers about the work of the agents in a period.")
    parser.add_argument("--from", dest="first", type=date.fromisoformat, required=True, help="first day, local time")
    parser.add_argument("--to", dest="last", type=date.fromisoformat, required=True, help="last day, included")
    parser.add_argument("--list", action="store_true", help="also print each session")
    return parser.parse_args()


def main():
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    arguments = read_arguments()
    period = Period(arguments.first, arguments.last)
    root = repository_root()
    files = list(find_transcripts(root, period))
    sessions = keep_each_answer_once(read_all(files, period))
    answers = [answer for item in sessions for answer in item.answers.values()]
    dollars = sum(cost_of(answer) or 0 for answer in answers)
    commits = count_commits(period)
    print(f"Period: {period.first} to {period.last}, local time")
    print_totals(files, sessions, commits, dollars)
    print_unknown_models(answers)
    print_numbers(sessions, root, period, commits, dollars)
    if arguments.list:
        print_sessions(sessions)


if __name__ == "__main__":
    main()
