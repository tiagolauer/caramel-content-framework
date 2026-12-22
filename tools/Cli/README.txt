ccf: tools for Caramel Content Framework pack authors
https://github.com/tiagolauer/caramel-content-framework

Nothing to install. Keep ccf.exe anywhere and run it from a terminal.

  ccf new-pack yourname.packname
      Creates a pack that is ready to edit in the current folder:
      manifest, one item, its icon and a Portuguese translation.
      Run it inside <game>\BepInEx\plugins and the game finds the pack.
      Options: --name "Pack Name"  --author "Your Name"  --out <folder>

  ccf validate <folder>
      Checks one pack, or every pack in a folder, without opening the game.

Step by step, with pictures: docs/first-pack.md in the repository above.
