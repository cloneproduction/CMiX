# Step 1.1 of docs/plans/vl-interfaces-plan.md: removes an interface from the Interfaces of a class
# when another interface of that class already brings it.
# Close the patch in vvvv first. Without --write, it only prints what it would remove.
# Usage: python tools/vl-interfaces-fix-double.py [--write]

import re
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

P = '{property}'
PATH = Path(__file__).resolve().parent.parent / 'CMiX.Engine' / 'CMiX_ENGINE.Definitions.vl'


def interfaces_of(node):
    block = node.find(P + 'Interfaces')
    if block is None:
        return []
    return [c.get('Name') for c in block.iter('Choice') if c.get('Kind') == 'InterfaceTypeFlag']


def ancestors(name, declared):
    found = set()
    for parent in declared.get(name, []):
        found.add(parent)
        found |= ancestors(parent, declared)
    return found


def doubles(path):
    declared = {}
    for node in ET.parse(path).getroot().iter('Node'):
        if node.get('Name') and node.find(P + 'Interfaces') is not None:
            declared[node.get('Name')] = interfaces_of(node)
    result = {}
    for name, own in declared.items():
        extra = [i for i in own if any(i in ancestors(j, declared) for j in own if j != i)]
        if extra:
            result[name] = extra
    return result


def main():
    write = '--write' in sys.argv
    raw = PATH.read_bytes()
    text = raw.decode('utf-8-sig')
    bom = raw.startswith(b'\xef\xbb\xbf')
    removed = 0
    for name, extra in sorted(doubles(PATH).items()):
        starts = [m.start() for m in re.finditer(r'<Node Name="' + re.escape(name) + r'"', text)]
        hits = []
        for start in starts:
            block = re.compile(r'<p:Interfaces>.*?</p:Interfaces>', re.S).search(text, start)
            body = re.compile(r'<Patch ', re.S).search(text, start)
            if block and body and block.start() < body.start():
                hits.append(block)
        if len(hits) != 1:
            print(f'STOP: {name} has {len(hits)} Interfaces blocks')
            return 1
        block = hits[0]
        inner = block.group(0)
        for interface in extra:
            pattern = re.compile(
                r'\r?\n[ \t]*<TypeReference[^>]*>\s*<Choice Kind="InterfaceTypeFlag" Name="'
                + re.escape(interface) + r'" />\s*</TypeReference>')
            inner, count = pattern.subn('', inner, count=1)
            if count != 1:
                print(f'STOP: {name} has no simple entry for {interface}')
                return 1
            removed += 1
            print(f'{name}: remove {interface}')
        text = text[:block.start()] + inner + text[block.end():]
    print(f'{removed} entries')
    if write:
        PATH.write_bytes(('﻿' if bom else '').encode('utf-8') + text.encode('utf-8'))
        print('written')
    return 0


if __name__ == '__main__':
    sys.exit(main())
