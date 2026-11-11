# SO-101 source and channel audit

The bundled example is the existing `rollout_main012_1008_004335` recording from the owner's GX10 workspace. It contains 1,797 timestamped rows over 59.9751 seconds. The source archive includes the trajectory CSV, episode metadata, producer snapshot, calibration, URDF, meshes and source manifest. The APK contains the imported recording and rendering assets. [Importer archive](../tools/so101/importer/source.zip) · [Provenance and hashes](../Assets/GhostLab/Resources/SO101/source-provenance.json)

The producer snapshot derives observation values from six position readings. It timestamps the loop before observing, then selects an action and clips values inside its send function. The separately appended action variable precedes that clipping operation. Episode metadata describes a clipped action, and the recording does not identify the precise capture-time code revision. The UI therefore labels the secondary skeleton **Logged target (unverified)**. Comparisons between observation and target on one row cannot establish tracking error.

The loop clock is relative. Independent sensing and actuation timestamps are unavailable. Recorded observations use source degrees for rotary joints and percent for the gripper. Import converts rotary values to radians. Success in the episode metadata is a source annotation. The viewer does not infer the object's physical outcome.

To reproduce the import, unpack the archive to a separate directory and run the importer with that directory as its source. It verifies the manifest, calibration and model hashes, timestamp order, finite values and binary STL structure. Missing channels remain absent. Measured interpolation is bounded by three median sample intervals. Gaps remain visible.

```sh
python tools/so101/importer/import_s0.py --source SOURCE_DIRECTORY --output Assets/GhostLab/Resources/SO101
python -m unittest discover -s tools/so101/importer
```

The SO-101 URDF and geometries are attributed to TheRobotStudio/SO-ARM100 at revision `a758567c3978dfeefe282ede0500085a48fe8f78` under Apache-2.0. Independent public redistribution clearance for the recording remains open. [Third-party notices](../THIRD_PARTY_NOTICES.md) · [Full original audit](https://github.com/goodboychan/GhostLab/blob/v0.6.0/docs/SO101_ASSET_AUDIT.md)
