---
name: publish-release
description: Find the current draft release on GitHub with the gh CLI, show its details, and publish it after confirmation. Use when the user wants to publish, ship, or cut a release.
---

# Publishing a Draft Release

Find the current GitHub draft release, show it, and publish it once the user confirms.

## Steps

1. Find draft releases:

   ```
   gh release list --limit 30 --json name,tagName,isDraft,createdAt \
     --jq '[.[] | select(.isDraft)] | sort_by(.createdAt) | reverse'
   ```

   - If none are drafts, report "No draft release found" and stop.
   - If more than one draft exists, list them and ask which to publish before continuing.

2. Show the draft's details so the user can review before shipping:

   ```
   gh release view <tagName> --json name,tagName,body,url --jq '{name, tagName, url, body}'
   ```

   Print the tag, name, URL, and release notes.

3. Ask the user whether to publish, using the `AskUserQuestion` tool. Do not publish without an explicit yes. Offer:
   - **Publish** -- mark the release as published (latest).
   - **Cancel** -- leave it as a draft.

4. If confirmed, publish it:

   ```
   gh release edit <tagName> --draft=false --latest
   ```

   Then confirm with the release URL. If the user cancels, leave the draft untouched and say so.

## Notes

- Publishing is outward-facing and hard to reverse -- always confirm the exact tag first.
- Do not create, delete, or re-tag releases here; this skill only publishes an existing draft.
