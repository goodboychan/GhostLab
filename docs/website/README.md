# GhostLab Quarto project page

English and Korean project pages prepared on November 18, 2026, against GhostLab **0.6.10**. They follow the existing [paired-task audits project page](https://kcsgoodboy.github.io/projects/paired-task-audits-on-device/): centered hero, resource buttons, TL;DR, metric strip, overview cards, a three-stage flow, media cards, evidence and limits.

- `index.qmd`: English.
- `index.ko.qmd`: Korean, retaining the app's English button names so the instructions match the headset. Captions, alt text, metadata and explanations are translated; the original screenshots and English demo are shared.

## Add it to the website

Copy the complete `projects/ghostlab/` directory into the root of `kcsgoodboy/kcsgoodboy.github.io`. Keep both QMD files and their shared `assets/` directory together. The intended English route is `/projects/ghostlab/`; the Korean filename follows the reference project's existing `index.ko.qmd` convention.

From that website's root:

```sh
quarto preview projects/ghostlab/index.qmd
quarto render projects/ghostlab/index.qmd
```

The QMD files inherit the website's navigation, light/dark theme and other project settings. Their shared CSS reproduces the existing `.paper-*` layout and adds GhostLab's teal accent, logo and responsive video. Korean text uses word-level wrapping and a roomier line height. No root configuration change is needed to render either page independently. Add a link from the site's project index or navigation separately if desired. Use the site's existing multilingual publication workflow when integrating the language variants; this package does not execute that workflow.

To preview this directory independently:

```sh
quarto preview projects/ghostlab/index.qmd --to html
quarto preview projects/ghostlab/index.ko.qmd --to html
```

Use the local HTTP preview rather than opening rendered HTML through `file://` when checking the YouTube player. YouTube requires a referring page for an embedded player; the page also includes an ordinary YouTube link. [YouTube embed error reference](https://developers.google.com/youtube/iframe_api_reference#onError)

## Included assets

| Asset | Original GhostLab repository source |
| --- | --- |
| `ghostlab-logo.png` | `docs/assets/ghostlab-logo.png`; original transparent PNG |
| Six numbered gallery JPEGs | `docs/gallery/`; native Quest 2 captures from 0.6.9, including the edited physical/VR comparison |
| `review-guide-0.6.10.png` | `docs/evidence/0.6.10/saved.png`; editor render, explicitly labeled |
| `ghostlab.css` | Project-page rules from the reference site's `assets/css/styles.css`, with scoped GhostLab additions |

Images are included locally so the page does not depend on anonymous access to a private GitHub repository. The supplied visual assets are copied byte for byte; no app screens were synthesized for this page.

## Facts to retain when editing

- The 120 public episodes are teleoperated demonstrations; the ACT policy used 80 for training. The bundled 60-second run is a separate policy execution with 1,797 samples.
- The latest YouTube ID is `N_KHN0hDETw`. The video contains 0.6.8/0.6.9 footage; it does not show the new 0.6.10 guide.
- The bundled Meta example and new local analysis work offline. New Meta generation needs the optional paired GX10 gateway.
- The tip trail is a forward-kinematics estimate, with physical holdout errors up to 18 cm. The application does not command the arm.
- The 72 FPS result covers 27 reports in a 27.329-second check, not a five-minute test or an independent usability study.
- The repository records a production-signed 0.6.10 Competition-channel upload on November 16. A separate-account installation and independent Quest 3/3S trial remain unverified.
- GitHub reported `goodboychan/GhostLab` as private on November 18. The page states this; revise that sentence after public access is actually enabled. The source URL is preserved.

## Validation

Both languages were rendered with Quarto **1.7.6** and checked in an isolated Edge browser at **1440 × 1100** and **390 × 1000**. Each page has one H1, all eight local images load, and neither viewport has page-wide horizontal overflow. Figure descriptions remain available as alt text without duplicate visible captions. Images and styles must be deployed with the QMD; a QMD file alone is not a complete page bundle.

The package is prepared for integration. It does not publish or modify the website repository.
