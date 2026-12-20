# Rules for CMiX.Hap

The root CLAUDE.md of CMiX applies too. These rules change it or add to it for the HAP player.

## Code patterns

- No static state. There is no exception list.
- A source file has at most 250 lines. `FileSizeTests` keeps it so.

## Documentation

- The documentation of the player goes into CMiX.Hap/README.md, which stays short.
- The thread rules are in README.md. Read them before a change that crosses a thread.

## vvvv

- A test patch is never inside a project folder. vvvv rebuilds that project at each save and fails on the locked dll.
- No agent edits a .cs file of a project that a running vvvv has loaded.
