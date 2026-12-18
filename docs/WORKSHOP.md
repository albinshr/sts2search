# Steam Workshop release

This repo has a Workshop workspace in `workshop/`. The generated mod files in `workshop/content/` are not committed.

## One-time setup

1. Download `ModUploader-osx-arm64.zip` from Mega Crit's official [sts2-mod-uploader v0.4.0 release](https://github.com/megacrit/sts2-mod-uploader/releases/tag/v0.4.0).
2. Extract it somewhere outside this repo, for example `~/tools/sts2-mod-uploader/`.
3. Open the Steam client and sign in with the account that will own the Workshop item.
4. Review `workshop/workshop.json`, `workshop/description.txt`, `workshop/image.png`, and `workshop/previews/`.

The first upload uses `"visibility": "private"`. Keep it private until the build passes review and you are ready to publish.

## Upload

```sh
./scripts/build-workshop.sh
~/tools/sts2-mod-uploader/ModUploader upload -w "$PWD/workshop"
```

The first successful upload creates `workshop/mod_id.txt`. Keep that file. It is the link between this workspace and the Workshop item. Commit it if you want other maintainers or machines to update the same item.

The uploader also creates `workshop/uploaded_content.txt`. That file is local review-status state and is intentionally ignored by git.

## Check review status

```sh
~/tools/sts2-mod-uploader/ModUploader status -w "$PWD/workshop"
```

The status is waiting, approved, or not approved. If the upload is not approved, the uploader prints which rule it broke.

## Publish

After approval, either:

- edit visibility on the Steam Workshop page, or
- change `"visibility"` in `workshop/workshop.json` to `"public"` and upload again.

Important: values in `workshop.json` overwrite the Workshop page on upload. If you edit fields on the web, keep the JSON in sync or remove those fields from the JSON.

## Update the mod

```sh
./scripts/build-workshop.sh
~/tools/sts2-mod-uploader/ModUploader upload -w "$PWD/workshop"
```

Update `changeNote` in `workshop.json` before each upload. The uploader reads `mod_id.txt`, so it updates the existing item instead of creating a new one.

## Review rules

Mega Crit scans every new Workshop submission. The main rules are:

- Code must be C# or GDScript. Native executables and libraries are rejected.
- Mods must not launch programs.
- Runtime-loaded or runtime-generated code is rejected. Declared Harmony prefixes, postfixes, transpilers, and reverse patches are allowed.
- Obfuscated or unreadable code is rejected.
- Global filesystem access is discouraged and may be restricted later.

This mod is plain C# and uses declared Harmony patches. It does not launch programs, load extra assemblies, generate code at runtime, or access the global filesystem. The scanner still makes the final decision.
