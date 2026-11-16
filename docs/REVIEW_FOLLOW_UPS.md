# Engineering review follow-ups

Version 0.6.2 covered the front replay/save flow and three runtime fixes. Version 0.6.9 added physical press stabilization. Version 0.6.10 adds review guidance, interior reversal detection and imported duration normalization. [Current verification](REVIEW_POLISH_0.6.10.md) · [0.6.2 record](TEST_RESULTS.md)

| Area | Follow-up |
| --- | --- |
| Store build | Establish ownership and backup of the production signing key. Inspect the merged hand-tracking requirement and supported headsets. Verify a separately signed build through the Competition channel on another account. |
| GX10 notes service | Move TLS negotiation into a time-bounded connection handler. Review independent cache reads and concurrent model generation. Add a device unpairing procedure. |
| External judge service | Define per-client fairness and interval normalization, preserve the client/server evidence contract, and separate request reading from inference capacity. Review numeric bounds, readiness, quotas and UTC day rollover (09:00 in Korea). |
| Recording correctness | Addressed in 0.6.10: interior turns, asymmetric excursion thresholds, flat peaks, final-sample duration normalization, and compatibility with stored notes and curated examples. Profile very large imported recordings separately. |
| Headset performance | Profile UI text allocation, snapshot encoding, storage writes and wrist camera buffers in the same foreground take. The earlier 18 FPS interval has no attributed cause. |
| Test coverage | Exercise physical pinch distances and reacquisition timing through the input adapter. Make importer tests self-contained from the source archive and add Python CI. |
| Release tooling | Ordinary test reports and captures now go to ignored `Logs/`, with selected evidence versioned separately (0.6.10). Continue consolidating remaining external packaging helpers. Store signing and upload are separate from local candidate verification. |
| Project maintenance | Audit template packages against actual scene, import and runtime dependencies. Review LAN defaults, identifiers and source-machine paths before wider distribution. Inventory old SDK caches, APKs and archives before moving them. Review action IDs and workbench responsibilities as features grow. |
