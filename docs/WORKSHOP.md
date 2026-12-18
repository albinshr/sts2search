# Steam Workshop release

This repo has a Workshop workspace in `workshop/`. The generated mod files in `workshop/content/` are not committed.

## One-time setup

1. Download `ModUploader-osx-arm64.zip` from Mega Crit's official [sts2-mod-uploader v0.4.0 release](https://github.com/megacrit/sts2-mod-uploader/releases/tag/v0.4.0).
2. Extract it somewhere outside this repo, for example `~/tools/sts2-mod-uploader/`.
3. Open the Steam client and sign in with the account that will own the Workshop item.
4. Review `workshop/workshop.json`, `workshop/description.txt`, `workshop/image.png`, and `workshop/previews/`.

The first upload uses `"visibility": "private"`. Keep it private until the build passes review and you are ready to publish.

## Upload

Quit Slay the Spire 2 before uploading. Steam can stop while preparing Workshop content when the game is running. If you have already tried to upload, fully restart Steam too.

```sh
./scripts/upload-workshop.sh
```

The script builds the mod, checks that the game is closed, then runs Mega Crit's uploader. Set `MOD_UPLOADER` if the uploader is not installed at `~/tools/sts2-mod-uploader/ModUploader`.

`workshop/mod_id.txt` links this workspace to the Workshop item. The uploader creates it after the first successful upload if it is missing. Keep it, and commit it if other maintainers or machines should update the same item. Do not delete it and retry: doing so creates a duplicate Workshop item.

If the uploader prints `k_EItemUpdateStatusPreparingContent` for more than a minute, stop it, quit the game, fully restart Steam, and run the script again.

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
./scripts/upload-workshop.sh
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
