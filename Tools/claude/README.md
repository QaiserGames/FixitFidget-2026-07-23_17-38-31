# Tools/claude: the helper scripts Claude uses on this project

Kept in the repo (16 Nov 2026) so a new chat finds them; the cloud workspace where they were written is temporary.
How they fit together is in the Project's "Start here" page (claude/START-HERE.md).

- `deploy_round.py <clone> <commit the Mac has> <tag>`: in a cloud clone, bundles the files changed between two commits
  (a tar, their md5s, the md5s the Mac should hold now, and `apply.sh`, which checks, extracts and verifies on the Mac).
- `mac_stage.py <repo> <list.txt> [--dry]`: stages a round's files in the Mac's repo from the linked computer's Linux shell,
  where git-lfs can't run (it writes LFS pointers by hand and copies the objects into `.git/lfs/objects`).
- `scope2.py <files...>`: finds C# local-name clashes (CS0136, CS0128) with a real parse (needs `tree_sitter` and
  `tree_sitter_c_sharp`), before Unity's compiler does.
- `sheet.py <folder> <out.jpg> <cols> <cellw> <names...>`: a labelled contact sheet of lab photos.
- `rep.py`: exact-match text replacement with a count check (`from rep import rep`).

Unity ignores this folder (it is outside Assets).
