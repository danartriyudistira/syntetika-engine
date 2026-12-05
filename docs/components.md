# Components and the product

Syntetika Engine is the combined product. Its audio and visual engines are developed in
separate private repositories and vendored here as source snapshots.

```text
syntetika-engine (this repo, product)
├── src/nota      vendored from syntetika-audio
├── src/openvj    vendored from syntetika-visual
├── components.json
└── scripts/vendor-component.ps1

syntetika-audio   Nota fork      AGPL-3.0-only
syntetika-visual  openVJ fork    GPL-3.0-or-later
syntetika-bridge  specs/schemas  GPL-3.0-or-later
```

## Source of truth

- Audio code is developed in `syntetika-audio`.
- Visual code is developed in `syntetika-visual`.
- The product owns integration, packaging, installer and the bridge contract.
- Do not edit `src/nota` or `src/openvj` here as the primary change. Make the change in the
  component repo, tag it, then vendor it.

## Split point

Both components were split from:

```text
split-base-2026-12-05
```

The initial pins are in `components.json`.

## Vendoring

```powershell
# from the product root
.\scripts\vendor-component.ps1 -Component audio -Ref main -Force
.\scripts\vendor-component.ps1 -Component visual -Ref main -Force
```

The script clones the component at `-Ref`, checks its marker file, and mirrors it into
`src/nota` or `src/openvj`. `-Force` is required because the destination is replaced.

After vendoring:

1. update `components.json` with the new commit;
2. build the product;
3. commit with `Vendor audio <ref>` or `Vendor visual <ref>`.

## Contracts

- `syntetika-bridge/project/` defines the `.syntetika` container and import rules.
- `syntetika-bridge/protocol/` defines the runtime bridge.
- Runtime bridge v2 is frozen; v3 is a draft.
- The product pins runtime v2 until both components ship v3.

## Licences

| Part | Licence |
|---|---|
| product / integration | AGPL-3.0-only |
| audio / Nota | AGPL-3.0-only |
| visual / openVJ | GPL-3.0-or-later |
| bridge spec | GPL-3.0-or-later |
| Ghost Arcade shaders | AGPL-3.0 |
