# GhostLab 검증 기록

## 0.6.0 설명 카드와 시간 이동

자동 검사에는 결측 구간을 가로지르는 가짜 방향 전환, 원본과 다른 클립에서의 점프, 저장 커서 보존, 원본 구간을 벗어나지 않는 짧은 재생, 늦게 돌아온 A 카드 응답이 B 화면을 덮어쓰는 회귀 사례가 포함된다. 서버에서는 손목 굽힘/회전 혼동, 임의 입력, 동시 요청의 중복 호출, 영구 호출 한도를 검사한다. [EditMode](evidence/EditTests-0.6.0.xml) · [PlayMode](evidence/PlayTests-0.6.0.xml)

Quest 2에서 Wi-Fi를 끄고 GX10 경로가 없음을 확인한 뒤, 동봉 예시에서 원본 4.20840초 집게와 12.60840초 손목으로 이동했다. Wi-Fi 복구 후 사용자가 만든 3.0–12.6084초 카드에는 Ember 문장 두 개와 원본 근거가 저장됐다. 첫 문장을 집은 기기 로그는 6.74170초와 어깨를 가리킨다. [기기 검증](evidence/Quest2-0.6.0-motion-notes.json) · [저장된 응답과 근거](evidence/Quest2-0.6.0-saved-note.json)

최종 APK로 교체한 뒤 같은 개인 카드를 Wi-Fi가 꺼진 상태에서 다시 열었다. **6.74s → Replay moment**는 6.74170초에 어깨를 강조하고 주변을 재생한 뒤, 저장 상태에서 7.94170초로 멈춘 것을 확인했다. Wi-Fi는 원래 상태로 복구했다. 전체 검사는 EditMode 78개, PlayMode 21개, 게이트웨이 4개가 통과했다. 공개용 컨테이너는 GX10에서 네트워크를 격리한 채 상태 확인과 동봉 구간 응답을 HTTP 200으로 반환했다.

0.5.0 데모의 5초와 15초를 Quest 원본 20초와 35.3초에 맞춰 확인했다. 베이스 앞 사각형은 편집 전 원본에도 있었다. 0.6.0에서 착용자는 같은 위치의 실제 시야에 사각형이 없었다고 보고했다. 녹화 과정에서 생기는 정확한 원인은 미확정이다. [원본·편집본 동시 비교](evidence/Quest2-0.5.0-raw-vs-export.jpg)

## 0.5.1 메타 루프

EditMode 74개, PlayMode 18개가 통과했다. 실제 메뉴를 손 입력으로 열었을 때 시뮬레이션 상태를 표시하고, 12초 끝에서 가상 집게가 출발점에 돌아오는지 검사했다. 중간으로 되감기, 가상 구간을 **Demo**로 저장, 재시작 후 같은 구간 복원, 실제 SO-101 예제로 돌아가기도 확인했다. [PlayMode 기록](evidence/PlayTests-0.5.1.xml)

## 0.5.0 작업대와 저장 카드

EditMode 74개와 PlayMode 17개가 모두 통과했다. 열어본 카드의 정지 자세가 프레임마다 새로 만들어지지 않는지, 시각 버튼을 얇게 만든 뒤에도 원래 영역으로 누를 수 있는지, Recenter 후에도 주광이 작업대와 같은 방향을 유지하는지 확인했다. [EditMode](evidence/EditTests-0.5.0.xml) · [PlayMode](evidence/PlayTests-0.5.0.xml)

## 0.4.2 검토 저장과 캡처 조작

최종 Unity 테스트는 EditMode 74개와 PlayMode 16개가 모두 통과했다. Quest 2 실측, 이전 클립 보존, 부분 저장, 화면 수정 및 버전별 검증 범위는 [SO-101 검증 기록](SO101_TEST_RESULTS.md)에 있다. [EditMode](evidence/EditTests-0.4.2.xml) · [PlayMode](evidence/PlayTests-0.4.2.xml)

## 0.3.0 SO-101 동작 기록과 오프라인 재생

Quest 2에서 실제 19.94초짜리 동작 기록을 재생하고, 팔과 주황색 끝 표시를 손으로 탐색했다. 네트워크를 끈 상태에서 선택 구간, 0.25배속, 예제 전환을 확인했다. 최종 빌드 기준 EditMode 71/71, PlayMode 12/12가 통과했다. [실기기 기록](evidence/Quest2-0.3.0-record-review.json) · [EditMode](evidence/EditTests-0.3.0.xml) · [PlayMode](evidence/PlayTests-0.3.0.xml)

## 0.2.2 정면 배치

Simulation, Recorded run, Live monitor에서 조절 메뉴를 열지 않고 앞 메뉴의 Recenter로 작업대를 정면에 놓을 수 있다. 높은 시선 기울기, 높이·거리·배율 선호, 가상 계획 보존, 기록 재생과 Live 세션 유지, 반대로 돌아선 메뉴를 되찾는 경우를 검사했다. EditMode 65개와 PlayMode 8개가 통과했다. [EditMode](evidence/EditTests-0.2.2.xml) · [PlayMode](evidence/PlayTests-0.2.2.xml)

Quest 2에서 21:41:15와 21:41:19에 오른손 선택·해제와 정면 배치가 기록됐다. 사용자가 “원하던 정면에 놓였어”라고 확인했다. 이어진 Edit path와 높이 편집은 업데이트 후 새 사용자 입력이다. [기기 로그](evidence/Quest2-0.2.2-start.log)

## 0.2.1 SO-101 및 화면 복귀

EditMode 65개와 PlayMode 7개가 통과했다. 실제 Quest 저장 파일의 두 완료 fingerprint, URDF 좌표 변환, 기록 탐색과 일시정지, 라이브 상태 만료·재연결, 착용 복귀와 작업대 찾기를 검사했다. 기기·네트워크 검증 결과와 남은 확인 항목은 [SO101_TEST_RESULTS.md](SO101_TEST_RESULTS.md)에 있다. 최종 XML은 [EditMode](evidence/EditTests-0.2.1.xml), [PlayMode](evidence/PlayTests-0.2.1.xml)에 있다.

## 증거 구분

앞서 Quest2OpenXR 샘플이 기기에서 실행됐다는 기록은 GhostLab의 입력·경로·저장 통과 증거로 전용하지 않는다. 아래 기록은 GhostLab 소스와 빌드에 대한 실행 결과로 갱신한다.

## 자동 검증 — 2026-11-07 KST, 0.1.1

Unity 6000.3.28f1의 실제 batchmode 프로세스로 실행했다. 모든 호출은 실제 GhostLab 프로젝트 경로와 단계별 `-logFile`을 사용했다.

| 작업 | 주요 인수 | 관찰 결과 | 증거 |
| --- | --- | --- | --- |
| Import·씬 생성 | `-batchmode -nographics -quit -buildTarget Android -executeMethod GhostLab.Editor.GhostLabSetup.Setup` | 성공, 소유 씬 생성; Build에서도 반복 실행 | [Setup.log](evidence/Setup.log) |
| EditMode | `-batchmode -nographics -runTests -testPlatform EditMode -testResults .../EditTests.xml` | **30 passed, 0 failed, 0 skipped** | [XML](evidence/EditTests.xml), [log](evidence/EditTests.log) |
| PlayMode | `-batchmode -runTests -testPlatform PlayMode -testResults .../PlayTests.xml` | **2 passed, 0 failed, 0 skipped** | [XML](evidence/PlayTests.xml), [log](evidence/PlayTests.log) |
| Android | `-batchmode -nographics -quit -buildTarget Android -executeMethod GhostLab.Editor.GhostLabSetup.Build` | ARM64 IL2CPP APK 생성, exit 0 | [Build.log](evidence/Build.log) |

0.1.0 작업 호출은 workspace의 `work/run-ghostlab.ps1 EditTests`, `PlayTests`, `Build` 순서였다. 0.1.1에서는 [tools/Verify.ps1](../tools/Verify.ps1)에 EditTests, PlayTests, Build를 차례로 전달했다. 종료 코드와 테스트 수 > 0, 실패 수 0을 함께 확인했다. 이전 28+2 결과는 `evidence/EditTests-0.1.0.xml`, `PlayTests-0.1.0.xml`에 보존했다. 최종 해시는 [build-info.json](evidence/build-info.json)에 있다.

0.1.1은 Show issue가 멈춘 뒤 Undo/Reset을 실행해도 IssueReplay flag가 남아 Preview 버튼을 잠그던 오류를 수정한다. 수정 전 순수 Core 실행에서 `validation=Pass, height=0.24, IssueReplay=True`를 재현했다. 이제 편집 명령으로 계획을 다시 만들면 issue replay 상태와 이전 fingerprint를 해제한다. Undo와 Reset 각각의 회귀 테스트 2건을 추가했고 30+2 모두 통과했다. APK 버전은 0.1.1/versionCode 2로 올렸다.

0.1.1 설치 후 사용자는 **“Preview가 활성화되고 완료·저장됐어”**라고 확인했다. [회귀 실기기 로그](evidence/Quest2-0.1.1-regression-2026-11-07.log)에는 오른손 Edit path → Reset(Blocked revision 627) → Show issue(내부 action ID Preview) → Undo(Pass revision 628) → Preview 실행이 기록됐다. [최종 저장 파일](evidence/Quest2-0.1.1-regression-session-2026-11-07.json)은 두 preset 모두 Completed/elapsed 10.5, Higher Obstacle 0.2498851180m/revision 628을 보존한다. 설치된 base.apk의 SHA-256을 직접 읽어 로컬 빌드와 일치함을 확인했고 [패키지 검증 기록](evidence/Quest2-0.1.1-package-verification.txt)에 남겼다. 이 수정 경로는 0.1.1에서 실제 손으로 확인했으며 아래의 이전 광범위 테스트는 명시된 0.1.0 증거로 보존한다.

EditMode에서는 두 프리셋의 실제 실패·성공·불가해, FK/IK 일치와 호출 순서 독립성, 경로 중간 충돌, 예산 소진, fingerprint/revision, Undo/Reset, 복구 후보, 명시적 Preview 확정, neutral/fresh pinch, Pause/Edit, 중복 lifecycle, 콜드 로드, 저장 손상과 숫자/스키마/JSON 형태 오류를 검사했다. 저장 실패 뒤 Saved 오표시, 재검사 중 두 번째 콜드 로드, 재검사 중 Edit가 Paused/Completed로 덮이는 경우도 회귀 검사했다.

PlayMode에서는 생성된 실제 씬을 로드하고 **입력 어댑터 경계에 합성 이벤트를 주입**했다. 높이 변경→검사→재생→pause/continue→완료→Edit, 배치 좌표 불변, 실제 파일 저장, 선택 취소를 검증했다. 실제 XR 손 이벤트 또는 마우스 장치로 수동 완주한 결과가 아니다. [Editor 미리보기](evidence/Editor-workbench.png)는 PlayMode 카메라 렌더이며 헤드셋 캡처가 아니다. 주요 텍스트·버튼과 경로 표시를 시각적으로 확인했다.

## Quest 2 실행

ADB 설치 명령: `adb -s 1WMHH84BC81205 install -r Builds/GhostLab.apk`.

실행 명령: `adb -s 1WMHH84BC81205 shell am start -S -a android.intent.action.MAIN -c android.intent.category.LAUNCHER -n com.ghostlab.workbench/com.unity3d.player.UnityPlayerGameActivity`.

첫 GhostLab 빌드의 설치 Success, OpenXR VISIBLE→FOCUSED, 앱 준비, `Blocked revision 0 evaluations 816`, Android의 실제 `File.Replace + previous valid backup` 저장/손상 복구 probe PASS를 확인했다. [Quest2-first-run.log](evidence/Quest2-first-run.log)에 보존했다. probe는 사용자 초안과 분리된 StorageProbe 디렉터리에서 실제 파일을 손상시켜 이전 정상본을 로드한 시험이다.

`GhostLab ready in 0.04s`는 **Awake 이후 준비 구간**만 측정한다. OS 실행 요청부터 첫 손 조작까지의 시작 시간, 사용자 착용 확인, 손 완주 또는 프레임 성능 수치로 해석하지 않는다.

최종 APK도 재설치 Success 후 23:17:41 KST에 FOCUSED, 23:17:45에 앱 준비(내부 구간 0.09s)·동일 Blocked 검사·파일 교체/백업 복구 PASS를 확인했다. [Quest2-final-run.log](evidence/Quest2-final-run.log)에 기록했다. 캡처 구간에서 Unity error 또는 fatal crash 로그는 없었다. OS의 GraphicsEnvironment 초기화 경고, HzOS minimum SDK 메타데이터 경고, 구형 hand-tracking permission 경고는 존재한다. OS는 두 hand-tracking permission 이름을 granted로 보고했다. 이 경고는 현재 실행을 막지 않았으며 향후 SDK 업데이트 검토 대상으로 남긴다.

SDK build-tools 36.0.0의 `apksigner verify --print-certs Builds/GhostLab.apk`가 성공했다. 서명자는 `CN=Android Debug`다. 로컬 설치용 APK이며 공개 배포용 서명키는 아직 설정하지 않았다.

`adb pull /sdcard/Android/data/com.ghostlab.workbench/files/GhostLab/session.json`으로 실제 앱 저장 파일도 읽었다. [Quest2-session.json](evidence/Quest2-session.json)은 스키마 1, 두 preset의 초기 0.10m draft와 elapsed 0을 보존한다. 이는 초기 디스크 저장 증거이며 사람이 편집한 draft의 복구 증거는 아니다.

## 실제 손 테스트 — 2026-11-07 KST

동일 APK 0.1.0/versionCode 1을 사용했다. 로컬 APK SHA-256은 `046bddd075f1afc10be6623fa23c67983a8a5493aba2de586c018d3379ffe47b`, 기기의 마지막 업데이트 시각은 2026-11-06 23:17:38이었다. 이번에는 코드를 수정하거나 재설치하지 않고 로그와 앱 자신의 저장 파일만 읽었다.

사용자는 손 추적을 켜 테스트할 수 있다고 답했고, 첫 요청에 **“Motion complete와 Saved가 보여”**라고 보고했다. 첫 완료 시점의 사용 손과 완료 스냅샷은 특정하지 않았다. [첫 손 테스트 로그](evidence/Quest2-hand-test-2026-11-07.log)에는 `hand 1`(어댑터의 오른손) 높이 선택·확정과 여러 높이의 Pass/Unreachable이 기록됐다. [첫 수집 저장 파일](evidence/Quest2-hand-test-session-2026-11-07.json)은 Lift Over revision 798, 0.4248918m의 Editing 상태다. 이는 사용자가 이후 편집한 현재 초안 증거이며 앞선 완료 보고의 직접 스냅샷으로 간주하지 않는다.

이어서 사용자는 **“왼손만으로 완료와 저장까지 됐어”**라고 답했다. [왼손 로그](evidence/Quest2-left-hand-2026-11-07.log)에서 00:20:45에 `hand 0`의 높이 0.2889m 확정, revision 1680 Pass, 00:20:48에 왼손 Preview 선택/실행을 확인했다. [왼손 완료 저장 파일](evidence/Quest2-left-hand-session-2026-11-07.json)은 Lift Over, revision 1680, height=committedHeight=0.2889258623m, recoveredDraft=false, workState=4(Completed), elapsed=10.5s, planFingerprint를 보존한다. **왼손 높이 편집→검사→Preview→완료→디스크 저장**은 사용자 보고와 실제 기기 증거로 확인했다.

재생 도중 00:20:53.279–53.850에는 양손 추적이 모두 소실된 구간이 있고 추가 Preview/Continue 실행 없이 완료 저장에 도달했다. 추적 소실만으로 replay가 정지해 남지 않는 실제 사례다. 의도적으로 손을 내려 쉬는 자세의 편안함 시험은 별도다. Undo를 안내했지만 해당 캡처에는 Undo action이 없고 새 높이 편집이 있으므로 **실기기 Undo 통과를 주장하지 않는다**.

이번 참여자는 개발 중 안내를 받은 사용자 1명이다. A18의 구두 도움 없는 신규 사용자 5명 연구에 포함하지 않는다. 완료 소요 시간, 좁은 의자, 독립 케이블 분리, 고정 5분 성능 수치는 측정하지 않았다.

## 기기별 기록

오른손 후속 시험에서 사용자는 **“Higher Obstacle도 오른손으로 완료·저장됐어”**라고 보고했다. [오른손 Higher Obstacle 로그](evidence/Quest2-higher-right-2026-11-07.log)는 00:23:52 오른손 Try another, 00:24:06 높이 0.2854m 확정/Pass revision 539, 00:24:08 오른손 Preview를 기록한다. [두 프리셋 완료 파일](evidence/Quest2-both-completed-session-2026-11-07.json)은 두 task 모두 Completed/elapsed 10.5를 보존한다. 최신 Lift Over는 추가 편집 후 0.2824480m/revision 2071, Higher Obstacle은 0.2854056m/revision 539다.

두 완료 파일을 확보한 뒤 ADB `am force-stop com.ghostlab.workbench`와 MAIN/LAUNCHER `am start`로 재실행했다. PID가 28128에서 30689로 바뀌었고, [재실행 로그](evidence/Quest2-reopen-2026-11-07.log)는 OpenXR FOCUSED, 앱 준비, 현재 Higher Obstacle의 재검사 Pass revision 539를 기록한다. [재실행 후 파일](evidence/Quest2-reopened-session-2026-11-07.json)을 이전 파일과 비교해 두 task의 ID·높이·committed 값·revision·Completed·elapsed·fingerprint·recovered flag 및 선택 preset이 모두 동일함을 확인했다. 이 검증은 실제 프로세스 재실행과 데이터 보존이며, 재실행 화면의 사용자 시각 확인이나 재생 중 일시정지 복구 시험으로 확대하지 않는다.

| 대상 | 상태 |
| --- | --- |
| Quest 2, Android API 34, ARM64 | 설치·OpenXR 실행·초기 검사·Android 파일 교체와 복구 Verified |
| Quest 3 | Not run |
| Quest 3S | Not run |
| Editor 마우스 입력 수동 완주 | Not run; 입력 경계의 합성 이벤트 PlayMode 테스트는 통과 |
| 실제 왼손 단독 | Lift Over 편집→Preview→완료→저장 Verified; Undo/Reset/재개/두 preset 전체 조합은 남음 |
| 실제 오른손 단독 | Try another→Higher Obstacle 편집→Preview→완료→저장 Verified |
| 두 완료 preset 재실행 | 실제 프로세스 재시작·현재 계획 재검사 Pass·두 완료 데이터와 선택 preset 보존 Verified |
| 재생 중 양손 추적 소실 | 실제 소실 구간 후 추가 Continue 없이 완료 저장 확인 |
| 헤드셋 탈착 후 정지·명시적 Continue | 사용자 Paused 화면 확인 + 실제 Paused 7.09s 파일, Continue 후 Completed 10.5s 파일 확인(0.1.0) |
| 의도적 드래그 중 추적 소실·재획득 | Not run; 합성 테스트 및 replay 중 추적 소실과 구분 |
| 케이블 분리 후 두 프리셋 완주 | Not run |
| 전체 시작 시간 20초 목표 | Not run |
| 좁은 팔걸이 의자·Meta XR Simulator | Not run |
| 워밍업 후 편집·재생 5분 CPU/GPU·메모리·dropped frames | Not run |
| 첫 사용자 5명 목표 | Not run, 정식 연구 0명; 안내를 받은 개발 참여 사용자 보고 1명 |
| Competition 채널 설치 | Not run |

## 수용 기준 추적

### 실제 Reset/Undo 및 헤드셋 복귀 기록(0.1.0)

사용자는 Reset/Undo 후 값이 복원되고 Saved가 보인다고 보고했다. [Reset/Undo 로그](evidence/Quest2-reset-undo-2026-11-07.log)는 여러 Reset/Undo와 추가 높이 편집을 포함한다. 마지막 명확한 쌍은 00:29:26 높이 0.2499m 확정 → 00:29:27 Reset(0.10m, Blocked) → 00:29:29 Undo(Pass revision 626)다. [저장 파일](evidence/Quest2-reset-undo-session-2026-11-07.json)에서 0.2498851180m/Editing/elapsed 0 복원을 확인했다. 안내한 28.5cm는 초기값이며 실제 최종 복원 값은 추가 편집 후의 약 25.0cm였다.

헤드셋 복귀 시험에서 첫 완료 보고 직후 수집한 [파일](evidence/Quest2-presence-recovery-session-2026-11-07.json)은 Higher Obstacle의 Paused/elapsed 7.0886558이었다. 사용자는 추가 확인에서 **“정면엔 Paused가 보이고 Continue가 활성화되어 있긴 해”**라고 현재 화면을 확인했다. Continue를 한 번 누르고 착용을 유지하도록 안내한 뒤 사용자는 **“Motion complete와 Saved가 보여”**라고 답했다. 이후 [완료 파일](evidence/Quest2-continue-completed-session-2026-11-07.json)은 같은 revision 626의 Completed/elapsed 10.5를 보존한다. [초기 복귀 로그](evidence/Quest2-presence-recovery-2026-11-07.log)와 [완료 관찰 trace](evidence/Quest2-continue-state-trace-2026-11-07.txt)를 보존했다. 최초 완료 응답만으로 통과를 선언하지 않고 현재 Paused 화면과 이후 실제 완료 저장을 구분했다.

자동/부분 검증은 전체 기기 수용 기준 통과와 구분한다.

| ID | 현재 증거와 남은 확인 |
| --- | --- |
| A01 | import/compile, 30+2 자동 테스트, 0.1.1 APK build 성공 |
| A02 | 왼손 Lift Over와 오른손 Higher Obstacle 편집·Preview·완료·저장, 오른손 preset 전환 확인. Undo·재개 포함 전체 조합은 남음 |
| A03 | 초기 Blocked, Issue replay 후 즉시 편집 테스트, Quest 2 Blocked 로그 |
| A04 | 다른 높이의 궤적/fingerprint 자동 검증, 양손의 실제 높이 변경과 Pass/Blocked/Unreachable 로그 확인 |
| A05 | 같은 EvaluateAt, FK 일치/순서 독립성, stale result 거절 테스트 |
| A06 | 양 끝 waypoint가 유효해도 Transfer 중간 충돌 검출 테스트 |
| A07 | 불가해/한계·예산 Unknown 테스트; 고정 분기와 연속 Cartesian 함수 |
| A08 | 평가 TCP 해제·목표 오차 자동 검증 + 두 preset의 실제 손 Preview/완료 보고와 Completed/elapsed 10.5 저장 |
| A09 | 자동 테스트 + 오른손 Reset→Undo 실제 action과 0.249885m 복원·Pass·디스크 저장 확인 |
| A10 | 실패 draft/두 preset 완료 저장, 재실행 후 재검사·값 보존, 이후 실제 Edit/높이 편집/Reset/Undo 저장 확인 |
| A11 | loss/cancel, committed 보존, neutral→fresh pinch, offset 재설정 구현/합성 검증; 실제 손 점프 관찰 Not run |
| A12 | 자동 회귀 테스트 + 헤드셋 탈착 후 사용자 Paused 화면 확인·7.09s 정지 저장, 명시적 Continue 후 완료·저장(0.1.0) |
| A13 | 실제 재생 중 양손 추적 소실 구간 후 Continue 없이 완료 저장. 의도적 휴식 자세 시험은 남음 |
| A14 | 이동·회전·배율 좌표 왕복과 placement/recenter fingerprint 불변 자동 검증 |
| A15 | 왼손 단독 Lift Over, 오른손 단독 Higher Obstacle 완료·저장. 좌우 각각 두 preset 및 Undo/Reset/재개의 전체 조합은 남음 |
| A16 | Not run — 좌석·도달성 사용자 관찰 필요 |
| A17 | 부분 준비 로그만 존재. 전체 시작 시간 Not run |
| A18 | Not run — 정식 연구 0명; 안내를 받은 개발 참여 사용자 보고 1명 |
| A19 | Not run — 대표 5분 성능 수치 없음 |
| A20 | 로컬 저장·계산, 서버/계정 코드 의존 없음. 케이블 분리 Not run |
| A21 | Windows 손상/스키마/숫자/형태/모델 변경 검사, Android 교체·백업 복구 probe PASS |
| A22 | Not run — 외부 업로드·공개 제출 수행 안 함 |

## 다음 실제 기기 확인

컨트롤러를 내려놓고 한 손으로 빛나는 점을 집어 24cm 정도로 올린다. `Ready to preview`에서 Preview를 누르고 손을 내려놓는다. `Motion complete`와 `Saved`를 확인한다. Edit path/Undo/Try another를 확인한 뒤 반대 손으로 반복한다. Higher Obstacle은 28cm가 자동 검증된 예시다. 값은 성공 임계값이 아니라 확인된 예시이며 실제 판정은 전체 궤적 검사다.

이후 드래그 중 손을 시야 밖으로 빼고 다시 보여 열었다 집기, 재생 중 헤드셋 탈착과 Continue, 종료/재열기, 케이블 분리, 좁은 의자, 5분 성능 순으로 확인한다. 결과를 기기 모델·APK SHA-256·관찰 시간과 함께 추가한다.
