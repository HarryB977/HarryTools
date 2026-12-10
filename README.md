# HarryTools
Tools I generally use in my Unity projects.

Each package lives in `Packages/<package-name>/` with its own `package.json` and `CHANGELOG.md`.

## Installing a package in a project
The packages are published on [OpenUPM](https://openupm.com/packages/?q=com.harryb97). With the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html), from the project folder:

```sh
openupm add com.harryb97.tools.multiscene
```

The CLI adds the OpenUPM registry to `Packages/manifest.json` with the required scopes, and Unity installs the dependencies that are on OpenUPM or the Unity registry. Updates show up in the Package Manager (**My Registries**) with the **Update** button.

A package can also be installed by git URL, with the package path and its version tag:

```json
"com.harryb97.tools.multiscene": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.multiscene#multiscene/1.2.3"
```

This way Unity does not resolve dependencies: the `com.harryb97.*` entries in the package's `package.json` also have to be added to the manifest.

## Editing a package from a project
1. In the project's manifest, point the package to the local copy of the repository:
   `"com.harryb97.tools.multiscene": "file:<local-path>/HarryTools/Packages/com.harryb97.tools.multiscene"`
2. Make the changes, bump the version in its `package.json` and note them in its `CHANGELOG.md`.
3. Commit, create the `<package>/<version>` tag (for example `multiscene/1.2.3`) and push both: `git push --follow-tags`.
4. Set the registry version back in the manifest. OpenUPM publishes the new version from the tag in about 15-30 minutes.

## Tags
Each version of each package has a `<package>/<version>` tag, where `<package>` is the name without `com.harryb97.tools.`. OpenUPM detects it with the `gitTagPrefix` `<package>/`, and the tag version must match the one in `package.json`. A published tag is never moved: if something needs fixing, the version is bumped.

## GUIDs
Each `.meta` must have a unique GUID. When creating a new package by copying another, regenerate the GUIDs of the copied `.meta` files; otherwise Unity reports GUID conflict errors when both packages are installed.
