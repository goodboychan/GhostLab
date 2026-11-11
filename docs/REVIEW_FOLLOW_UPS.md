# Engineering review follow-ups

Version 0.6.2 covers the front replay/save flow and three runtime fixes. The remaining review items are queued for a separate change. [Release verification](TEST_RESULTS.md)

| Area | Follow-up |
| --- | --- |
| Store build | Establish ownership and backup of the production signing key. Inspect the merged hand-tracking requirement and supported headsets. Verify a separately signed build through the Competition channel on another account. |
| GX10 notes service | Move TLS negotiation into a time-bounded connection handler. Review independent cache reads and concurrent model generation. Add a device unpairing procedure. |
| External judge service | Define per-client fairness and interval normalization, preserve the client/server evidence contract, and separate request reading from inference capacity. Review numeric bounds, readiness, quotas and UTC day rollover (09:00 in Korea). |
| Recording correctness | Detect interior direction changes across a longer continuous span and test asymmetric excursions and thresholds. Test imported duration rounding at the final sample. Preserve existing stored notes and curated examples through any change in event ranking. |
| Headset performance | Profile UI text allocation, snapshot encoding, storage writes and wrist camera buffers in the same foreground take. The earlier 18 FPS interval has no attributed cause. |
| Test coverage | Exercise physical pinch distances and reacquisition timing through the input adapter. Make importer tests self-contained from the source archive and add Python CI. |
| Release tooling | Move reproducible build and packaging steps into the repository. Route ordinary verification outputs to ignored logs and keep versioned test evidence for releases. |
| Project maintenance | Audit template packages against actual scene, import and runtime dependencies. Review LAN defaults, identifiers and source-machine paths before wider distribution. Inventory old SDK caches, APKs and archives before moving them. Review action IDs and workbench responsibilities as features grow. |
