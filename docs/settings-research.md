# Settings of CMiX: research

Status: research, no decision. Started 2027-01-01.
The question: how must CMiX store, load, change and save its settings?

In the tables of sources, **Opened** means that the page or the code was read. **Extract** means that only the text in a search result was read: open the page before a decision depends on it.

## 1. The short answer

- The word "settings" covers five different things in CMiX today: the taste of the user, the facts of the PC, the state of the last session, the secrets, and the defaults of the package. They have different lives, and most are in one file.
- The sources agree on three points: separate the state from the settings, never lose a file that you cannot read, and give each part of the application only its own settings.
- No source asks for a large framework. The general .NET configuration library reads settings. Its Options page describes no way to write them back.
- The best models for CMiX are KiCad (the types and the migration), TiXL (the same language, the same kind of product) and Blender (the UX).

## 2. What CMiX does today

| What | Where | Kind | Saved |
|---|---|---|---|
| Language, key hints, render list log | `studio-settings.json`, `Interface` | Taste of the user | At close |
| Number of engines in the Network list | `studio-settings.json`, `Interface` | State of a view | At close |
| The areas of the window | `studio-settings.json`, `Interface.Areas` | State of the session | At close |
| The last added types | `studio-settings.json`, `Interface.RecentAdds` | State (a history) | At close |
| Redis address, port, key prefix, peer name | `studio-settings.json`, `Redis` | Fact of the PC and the venue | At Connect |
| Redis password | `studio-settings.json`, `Redis.Password`, plain text | Secret | At Connect |
| Redis credential | Windows Credential Manager | Secret | By the user |
| Autosave: on, minutes, folder | `studio-settings.json`, `AutoSave` | Taste, and one path of the PC | At close |
| Shortcuts | `%AppData%\CMiX\studio-shortcuts.json` | Taste of the user | At once |
| Presets | `%AppData%\CMiX\Presets` | Work of the user | At once |
| Theme | `theme.json`, next to the program | Set by hand | Never |
| Start page list (planned) | `%AppData%\CMiX\start-page.json` | State (a history) | Planned |

### Weak points, each read in the code

| # | What can happen | Where |
|---|---|---|
| 1 | A settings file that cannot be read gives the defaults, with no message. The next change writes the defaults over the file. The settings are lost | `JsonSettingsFile.Load`, `StudioSettingsFile.SaveCurrent` |
| 2 | The interface and the autosave settings are saved at close, and after an error that CMiX catches. A power cut or a kill of the process loses the changes of the session | `MainWindow.axaml.cs:74`, `CrashSave.Save` |
| 3 | Connect builds a new settings object and copies each section by hand. A new section that nobody adds there is lost at the next Connect | `SyncSetup.EditedSettings`, lines 161 to 168 |
| 4 | Two Studios on one PC write the same file. The last one to write wins. This is more likely since the file moved from the program folder to the user folder, because two builds now share it | `StudioSettingsFile` |
| 5 | The file has no version number. A rename of a key loses its value with no message | `StudioSettings` |
| 6 | An unknown key survives in the file, in `Interface` and in `AutoSave`, but not in `Redis` | `RedisSettings` has no `ExtensionData` |
| 7 | The password can be in plain text | `RedisSettings.Password` |
| 8 | A save renames a temporary file, which is good, but it does not force the data to the disk first. A power cut can leave an empty or damaged file | `ProjectSerializer.WriteFile` |
| 9 | The theme is next to the program. An uninstall deletes it | `ThemeSettings.DefaultPath`, `chocolateyuninstall.ps1` |

## 3. What other products do

### Products that CMiX follows

| Product | What it does | For CMiX | Source |
|---|---|---|---|
| Blender | One file for the preferences (`userpref.blend`), one for the startup scene and its areas (`startup.blend`), small separate files for recent files, recent searches and bookmarks | The areas are not a preference. Each history has its own file | [Source code, BKE_appdir.hh](https://raw.githubusercontent.com/blender/blender/main/source/blender/blenkernel/BKE_appdir.hh) (Opened) |
| Blender | A note of the developers says: "we should re-evaluate user preferences, possibly splitting out system/hardware specific preferences" | Blender mixes the user and the PC, and its developers question it | [Source code, BKE_blendfile.hh](https://raw.githubusercontent.com/blender/blender/main/source/blender/blenkernel/BKE_blendfile.hh) (Opened) |
| Blender | The preferences are saved at exit by default. "Load Factory Preferences" does not change the startup file | A reset of the taste must not reset the areas | [Manual, Preferences](https://docs.blender.org/manual/en/dev/editors/preferences/introduction.html) (Extract) |
| Blender | A folder named `portable` next to the program holds all the user files | An idea for a PC of a show that must not depend on the Windows user | [Manual, Directory Layout](https://docs.blender.org/manual/en/4.0/advanced/blender_directory_layout.html) (Extract) |
| TiXL | `userSettings.json` for the editor, `projectSettings.json` for the application. Each is one class with a shared base `Settings<T>` | One class per file, one shared reader and writer. But its base uses static state, which CMiX forbids | [Settings.cs](https://github.com/tixl3d/tixl/blob/main/Core/IO/Settings.cs) (Opened) |
| TiXL | A file that exists but cannot be read is never written again in this session: "that would silently destroy the user's real config" | The direct answer to weak point 1 | [Settings.cs](https://github.com/tixl3d/tixl/blob/main/Core/IO/Settings.cs) (Opened) |
| TiXL | The audio input of the PC is "kept out of the project file so shared projects stay portable" | The rule for each fact of a PC | [CoreSettings.cs](https://github.com/tixl3d/tixl/blob/main/Core/IO/CoreSettings.cs) (Opened) |
| TiXL | The folder has the version in its name, for example `TiXL4.2`, so two installs "don't clobber each other's settings" | One answer to weak point 4. The cost: each new version must import the old settings | [FileLocations.cs](https://github.com/tixl3d/tixl/blob/main/Core/Settings/FileLocations.cs) (Opened) |
| TiXL | The shipped defaults are a second folder that is only read. The user file wins | The same idea as the copy that CMiX makes since today | [UserData.cs](https://github.com/tixl3d/tixl/blob/main/Core/Settings/UserData.cs) (Opened) |
| vvvv gamma | `--settings C:\path\to\settings.xml` starts with another settings file | Cheap, and useful for a second Studio and for tests | [The Gray Book](https://thegraybook.vvvv.org/reference/hde/settings.html) (Opened) |
| vvvv gamma | "the installer doesn't know about the settings at all" | The installer of CMiX must become like this, after the first update | [Forum](https://forum.vvvv.org/t/installing-new-gamma-overwrites-previous-settings/19443) (Opened) |
| Bitwig | Application preferences in the Dashboard. Project values in the project | The same separation as CMiX | [User guide](https://www.bitwig.com/userguide/latest/the_dashboard/) (Opened for the pages, Extract for the project part) |

### Show control and media servers

| Product | What it does | For CMiX | Source |
|---|---|---|---|
| disguise | Settings of the machine and settings of the project. "Advanced machine settings take precedence over project settings." Window mode and the number of heads are described for the type of machine | A PC can need a value that no project may change | [Manual](https://help.disguise.one/designer/manager/advanced-machine-settings) (Opened) |
| OBS Studio 31 | Split `global.ini` into an "app" configuration and a "user" configuration | A live product did this split late | [Release notes](https://obsproject.com/blog/obs-studio-31-0-release-notes) (Extract) |
| OBS Studio | The migration of the split failed on some PCs: an error of the copy stopped the program, and a pull request had to catch it | Test the migration with a failed copy | [Pull request 11397](https://github.com/obsproject/obs-studio/pull/11397) (Opened) |
| grandMA3 | A user (login, rights, screens) points to a user profile (how values read, how encoders behave) | Only useful if several operators share one PC | [Manual](https://help.malighting.com/grandMA3/2.3/HTML/user_settings.html) (Opened) |

### Products with a good settings architecture

| Product | What it does | For CMiX | Source |
|---|---|---|---|
| KiCad | One class per file. Each has a schema version and migrations that change the JSON before it is loaded. To add or remove a value needs no new version | The simplest complete model for weak point 5 | [Settings Framework](https://dev-docs.kicad.org/en/components/settings/) (Opened) |
| KiCad | A separate local file for state: "there will be no ill effect if the entire file is deleted" | The best test to tell a state from a setting | [Settings Framework](https://dev-docs.kicad.org/en/components/settings/) (Opened) |
| KiCad | Two sessions: "The last session to close 'wins'". Closed as a limit of the design | The same fault as weak point 4. They accepted it | [Bug 1824973](https://bugs.launchpad.net/bugs/1824973) (Opened) |
| VS Code | Each setting declares its scope. A setting with the scope `machine` is never synchronized to another PC | The scope belongs to the declaration of the setting, not to the code that saves it | [Contribution points](https://code.visualstudio.com/api/references/contribution-points) (Opened) |
| VS Code | Three stores: settings, state (`globalState`, `workspaceState`) and `secrets`, which is encrypted | The same three kinds as in CMiX | [Common capabilities](https://code.visualstudio.com/api/extension-capabilities/common-capabilities) (Opened) |
| Unity | A setting is one object: key, default, scope. The scope selects the store. It keeps its default, so it can be reset | Good for a reset button per value. More machinery than CMiX needs for about 20 values | [Settings Manager](https://docs.unity3d.com/Packages/com.unity.settings-manager@2.0/manual/index.html) (Opened) |
| Unreal | Twelve layers of files. The later file wins | The warning example: powerful, and hard to know where a value comes from | [Configuration files](https://dev.epicgames.com/documentation/unreal-engine/configuration-files-in-unreal-engine) (Opened) |
| Godot | Editor settings are separate from project settings and are saved when they change | Save at the change, not at close | [EditorSettings](https://docs.godotengine.org/en/stable/classes/class_editorsettings.html) (Extract) |

## 4. Standards and platform documents

| Subject | What it says | For CMiX | Source |
|---|---|---|---|
| The kinds of files | Separate folders for config, state, data and cache. State is "logs, history, recently used files" and "view, layout, open files, undo history" | The areas and the recent adds are state, by the words of the standard | [XDG Base Directory 0.8, 2021](http://specifications.freedesktop.org/basedir/latest/) (Opened) |
| Roaming or Local | `%AppData%` can follow the user to another PC. `%LocalAppData%` is "per-user-per-machine" | The Redis address and the autosave folder belong to Local if the venue uses roaming profiles. With no such profiles, there is no difference | [R. Chen, 2005](https://devblogs.microsoft.com/oldnewthing/20050701-09/?p=35133) (Opened) |
| Windows app data | For packaged apps, roaming data is not supported since Windows 11. Values that depend on each other are saved as one unit. The data can have a version | Do not build on roaming. Save the Redis values together | [Microsoft Learn, 2026](https://learn.microsoft.com/en-us/windows/apps/develop/data/store-and-retrieve-app-data) (Opened) |
| .NET options | Classes "depend only on the configuration settings that they use". Checks can run at the start (`ValidateOnStart`) | Take the two principles. The library itself reads files, and the page shows no write | [Options pattern, 2026](https://learn.microsoft.com/en-us/dotnet/core/extensions/options) (Opened) |
| Avalonia | A JSON file in the user folder. Save a short time after the change, not at each change. On an error, give the defaults | Confirms the JSON file and the delayed save. Its error rule is the cause of weak point 1 if a save follows | [Data persistence](https://docs.avaloniaui.net/docs/how-to/data-persistence-how-to) (Opened) |
| Safe write | Write a temporary file, flush it to the disk, then rename it. NTFS protects the names of files, not their content | CMiX does the rename and not the flush | [Microsoft archive blog](https://learn.microsoft.com/en-us/archive/blogs/adioltean/how-to-do-atomic-writes-in-a-file) (Opened) |
| Passwords | Encrypt a password. The Credential Manager uses the account of the user. Other programs of the same user can read it | CMiX has this already. The open question is only the plain text field | [G. Barré, 2019](https://www.meziantou.net/how-to-store-a-password-on-windows.htm) (Opened) |

## 5. Papers and studies

| Work | What it found | For CMiX | Source |
|---|---|---|---|
| Xu et al., *Hey, You Have Given Me Too Many Knobs!*, FSE 2015 | Most users set only 6 to 17 % of the parameters. Up to 54 % are almost never set. In one product, 52 % could be hidden or removed, which touched fewer than 1 % of the users | Before a new setting, ask if a good default is enough | [Review with the numbers](https://neverworkintheory.org/2016/06/09/too-many-knobs.html) (Opened), [paper](https://doi.org/10.1145/2786805.2786852) (Extract) |
| Xu et al., *Early Detection of Configuration Errors*, OSDI 2016 | At one company, 75 % of the severe configuration failures came from values that nobody checks until they are used, such as a backup path | Check the autosave folder at the start, not at the first autosave. A crash is the worst moment to learn that it does not exist | [Summary](https://blog.acolyer.org/2016/11/29/early-detection-of-configuration-errors-to-reduce-failure-damage/) (Opened), [paper](https://www.usenix.org/conference/osdi16/technical-sessions/presentation/xu) (Extract) |
| Xu, Pandey, Klemmer, *An HCI View of Configuration Problems*, 2016 | Many configuration errors come from the interface, not from the person. A text file gives no help | Each setting that an operator needs must be in Preferences. `theme.json` is not | [arXiv 1601.01747](https://arxiv.org/abs/1601.01747) (Opened, abstract) |
| Pillai et al., *All File Systems Are Not Created Equal*, OSDI 2014 | 60 faults after a crash in 11 well known programs that write files | To write a file safely is hard. Do it in one place. The study is on Linux, not on NTFS | [USENIX](https://www.usenix.org/conference/osdi14/technical-sessions/presentation/pillai) (Opened, abstract) |
| Mackay, *Triggers and Barriers to Customizing Software*, CHI 1991 | 51 users, four months. People customize to make a new version work as the old one. The main barrier is time | An update that loses settings costs the user the work they like least | [Paper](https://www.lri.fr/~mackay/pdffiles/CHI91.Triggers.pdf) (Extract) |
| Spool, *Do users change their settings?*, 2011 | Less than 5 % of the users of Word changed a setting. Programmers and designers often changed 40 % or more. Autosave was off for most, because of a mistake in the defaults | The defaults are the product. The users of CMiX are nearer to the designers. The article gives no exact sample | [UIE](https://archive.uie.com/brainsparks/2011/09/14/do-users-change-their-settings/) (Opened) |
| Hadlow, *The Configuration Complexity Clock*, 2012 | "At a certain level of complexity, hard-coding a solution may be the least evil option" | A value that only a developer changes can stay in the code | [Copy of the article](https://gwern.net/doc/www/mikehadlow.blogspot.com/9f8cf24f7d2f4a1723bb65c140e0e360adc35ae9.html) (Opened) |

## 6. What users complain about

| Where | The complaint | Source |
|---|---|---|
| Kid3 (KDE) | Settings and recent files in one file. The file changes all the time, so it cannot be compared or shared. Fixed: the state has its own file | [Bug 441573](https://bugs.kde.org/show_bug.cgi?id=441573) (Opened) |
| Geany | Recent files of several PCs give conflicts in the configuration file | [Mailing list](https://lists.geany.org/hyperkitty/list/users@lists.geany.org/thread/55ZGIAO75QDDZ2IFHKNMBT4DHZM337AV) (Extract) |
| Krusader, Inkdrop | The same request: separate the state | [Krusader 18](https://invent.kde.org/utilities/krusader/-/issues/18), [Inkdrop](https://forum.inkdrop.app/t/separate-app-state-out-of-config-cson/3253) (Extract) |
| GNOME | Apply a change at once. Use an Apply button only for a group that needs it | [GNOME guidelines](https://wiki.gnome.org/Design/HIG/Planning/Configuration) (Extract) |

CMiX follows the GNOME rule already: all is instant, and only the Redis group has Connect.

## 7. Where the sources disagree

- **One folder for all versions, or one per version.** Blender and TiXL use one per version: two versions never disturb each other, but each new version must import. The package of CMiX replaces the old version, so one folder is simpler.
- **Who wins: the PC or the project.** In disguise the machine wins. In VS Code the project wins, except for the settings that declare the machine scope. CMiX needs no answer as long as no value exists in both places.
- **A file that cannot be read.** Avalonia advises the defaults. TiXL gives the defaults and protects the file. TiXL is safer.
- **Two sessions.** KiCad accepts that the last one wins. No source gave a proven method to merge. Small files that are saved at the change make the loss smaller.

## 8. Three directions

### A. Repair, and keep one file
Fix the weak points 1, 2, 3, 6 and 8 in the code of today.
- Good: small, no migration.
- Bad: taste, PC and state stay together. Weak point 4 stays.

### B. One small file per kind (my advice)

```
┌───────────────────────────┐
│ %AppData%\CMiX            │
├───────────────────────────┤
│ preferences.json          │  language, key hints, autosave
│ connection.json           │  Redis address, peer name
│ state.json                │  areas, last added types
│ start-page.json           │  recent projects, pins
│ studio-shortcuts.json     │  the keys
│ Presets                   │  the work of the user
└───────────────────────────┘
```

- Each file has one class and one owner in the code. They share one reader and writer, which holds the rules: a version, a protected file when it cannot be read, a save shortly after a change, a safe write.
- The pattern is the one of KiCad (one class per file, migrations) with the protection of TiXL.
- Good: a lost state costs nothing. Connect cannot delete another section. The package ships only `connection.json`. A backup or a copy to another PC takes the files that it needs.
- Bad: one migration from `studio-settings.json`, which must be tested with a failed copy (see OBS).

### C. A settings framework
Each value is an object with a key, a default, a scope and a check, as in Unity or VS Code. Preferences can build its pages from this list.
- Good: a reset per value, a search in Preferences, one place for the checks.
- Bad: much machinery for about 20 values. Worth it only if plugins or many more settings come.

B does not block C: the files stay the same.

## 9. Rules to discuss

1. **The delete test.** If the user loses nothing when the file is deleted, it is state. Else it is a setting.
2. **A file that cannot be read is never overwritten.** The Studio starts with the defaults, keeps a copy of the file and tells the user.
3. **Save shortly after the change,** not only at close.
4. **A part of the code gets only its own settings,** never the whole file.
5. **Check at the start** what is used only in an emergency: the autosave folder.
6. **A new setting needs a reason.** First ask if a good default is enough.
7. **No fact of a PC goes into a project,** and no taste of a user.

## 10. Questions for the owner

1. Do several people use the same Windows account on a PC of the show? If yes, user profiles become a subject. My advice: no profiles now.
2. Must all the PCs of the show get the same connection from one place? Then the connection can come from a shared file. My advice: the package ships it, as today.
3. Do two Studios run on one PC? If yes, `--settings`, as in vvvv, is the cheap answer.
4. Can the plain text password disappear, with only the Credential Manager? My advice: yes. Old files with a password need one move.
5. Which direction: A, B or C? My advice: B.

## 11. What was not found

- A paper about the settings of creative or show software. The papers are about servers and word processors.
- The reason of the OBS split: the release notes only name it.
- Official documents on the settings files of Resolume, Notch and QLab.
- A proof that a rename on NTFS is safe after a power cut. Microsoft does not promise it for .NET.
- The paper of Mackay could not be opened: its site has a fault in its certificate. The numbers come from extracts.
- The manual pages of Blender refused the reader. Their rows come from the source code or from extracts.
