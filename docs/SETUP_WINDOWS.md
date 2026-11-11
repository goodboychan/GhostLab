# GhostLab Windows 개발 환경

## 실제 위치와 조사 결과

- 프로젝트는 `C:\Users\kcsgo\Documents\Codex\2026-11-06\wl-3\outputs\GhostLab`에 있다.
- 현재 PRD와 구현 프롬프트는 `C:\Users\kcsgo\Downloads\GhostLab_Implementation_Pack_v1_2.zip`에서 가져왔다. 프로젝트 docs의 두 파일은 원본과 SHA-256이 같다.
- 요청문 원본은 `C:\Users\kcsgo\.codex\attachments\92df3da4-8b7b-40a0-99dd-6b4fa3b5912f\붙여넣은 텍스트.txt`다.
- START_HERE 원본은 `C:\Users\kcsgo\Downloads\START_HERE.txt`다.
- 착수 시 상위 폴더는 Git 저장소가 아니었다. 조사한 상위 경로와 프로젝트 아래에 AGENTS.md가 없었다.
- 실행 중인 기존 Quest2OpenXR 프로젝트에서 검증한 설정을 바탕으로 GhostLab 프로젝트를 생성했다.

## 고정한 도구

| 구성 | 버전 또는 설정 |
| --- | --- |
| Unity Editor | 6000.3.28f1, revision 8f082d2fe476 |
| URP | 17.3.0 |
| OpenXR Plugin | 1.17.1 |
| XR Hands | 1.8.1 |
| XR Management | 4.6.0 |
| Input System | 1.19.0 |
| XR Interaction Toolkit | 3.5.1, 기존 패키지 유지 |
| Unity Meta OpenXR | 2.5.1, 선택적 Display Utilities와 lifecycle 기능 비활성 |
| Newtonsoft JSON | 3.2.2, 저장 스키마·숫자 검증에 사용 |
| Test Framework | 1.6.0 |
| Android | ARM64, IL2CPP, min API 32, target API 34 |
| Rendering | Vulkan, Linear, URP Unlit, MSAA 4x, render scale 1, HDR·그림자·후처리 비활성 |
| Android NDK | Editor 내장 27.2.12479018 |
| OpenJDK | Editor 내장 17.0.18 |
| SDK build tools | Editor 내장 36.0.0 |
| 앱 | com.ghostlab.workbench, 0.6.0, versionCode 16 |

전체 해석 버전은 Packages/manifest.json과 Packages/packages-lock.json에 고정한다. Meta XR Core/Interaction SDK는 이 프로젝트의 직접 의존성에 추가하지 않았다. 선택 근거는 DECISIONS.md에 기록했다.

## 실행 가능한 검증

| 작업 | 실제 접근 |
| --- | --- |
| C# 소스·설정·문서 수정 | 로컬 프로젝트에 가능 |
| Unity import / compile | 설치된 Editor의 batchmode로 실행 |
| EditMode / PlayMode | 설치된 Unity Test Framework로 실행 |
| Android build | 내장 SDK·NDK·JDK 사용 가능 |
| Quest 2 설치와 로그 | 승인된 ADB 연결 가능 |
| 실제 손 조작 | 헤드셋 착용과 사용자 동작 필요 |
| Meta XR Simulator / Operator | 이번 환경에서 별도 연결·실행 검증 안 됨 |
| Quest 3/3S | 연결된 장치가 없어 Not run |

## 열기와 빌드

1. Unity Hub에서 이 GhostLab 폴더를 추가하고 6000.3.28f1로 연다.
2. `GhostLab > Set up owned scene`은 전용 씬의 `__GhostLabOwned` 루트를 갱신한다. 반복 실행할 수 있다.
3. `Assets/GhostLab/Scenes/GhostLabMain.unity`를 연다.
4. Android를 활성 빌드 대상으로 선택한 뒤 `GhostLab > Build Android APK`를 실행한다.
5. 결과는 `Builds/GhostLab.apk`다. Unity에 포함된 platform-tools/adb.exe로 설치할 수 있다.

Editor 실행 파일은 `C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe`다.
Android 도구는 그 Editor의 `Data/PlaybackEngines/AndroidPlayer` 아래에 있다.

자동 실행 예시는 다음과 같다.

```powershell
& 'C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe' -batchmode -nographics -quit -projectPath '<GhostLab 절대 경로>' -buildTarget Android -executeMethod GhostLab.Editor.GhostLabSetup.Build -logFile '<로그 절대 경로>'
```

테스트는 Test Runner의 EditMode와 PlayMode에서 GhostLab 테스트를 실행한다.

## 기기와 조작

Quest 설정에서 Hand Tracking을 켜고 컨트롤러를 내려둔다. 앱에서는 엄지와 검지 사이의 pinch를 사용한다. 손잡이 가까이에서 pinch를 시작해 위아래로 움직이고 손가락을 펴서 확정한다. 버튼 가까이에서 pinch 후 놓으면 버튼이 작동한다. 왼손과 오른손이 같은 어댑터를 사용한다.

추적이 끊기면 마지막 후보가 보존된다. 손을 다시 보여 주고 손가락을 편 다음 새로 pinch한다. Preview가 진행되는 동안 손을 내려도 재생 시계는 계속된다. 헤드셋 착용 해제나 앱 중단 후에는 Continue를 명시적으로 눌러야 한다.

Editor Play Mode에서는 마우스로 손잡이를 드래그하거나 버튼을 클릭할 수 있다. 손으로 누르는 **Recorded run**에서 약 60초의 실제 기록을 열고 **Play**, **Back 5s**, **Forward 5s** 또는 타임라인으로 탐색한다. **Live monitor**는 GX10 Follower의 읽기 전용 관찰을 시작한다. GX10 주소·발행기와 관찰 종료 동작은 SO101_PROTOCOL.md에 있다.

원하는 정면을 바라보고 **Recenter**를 집었다 놓으면 **Centered**가 잠깐 나타난다. 기록 화면에서는 버튼이 Details 본문 오른쪽에 있다. 기존 높이·거리·배율 선호를 사용한다. 헤드셋 착용 후 추적이 돌아오면 작업대를 현재 좌석 앞에 배치한다. 작업대가 시야·도달 범위 밖에 있으면 **Find table**로 되찾을 수 있다. [회사 Quest 3 설치와 첫 사용자 시험](../tools/quest/START-KO.txt)

## 저장

`Application.persistentDataPath/GhostLab/session.json`에 두 프리셋의 최근 초안과 배치 선호를 저장한다. Android 앱 데이터 경로는 기기에서 확인한다. 이전 정상 저장은 `session.previous.json`이다. 손상 파일은 `.unreadable-*` 사본으로 남긴다.

저장은 직렬화된 스냅샷을 작업 스레드에서 순차 기록한다. Saved는 해당 쓰기가 성공한 뒤 표시한다. 장시간 드래그는 1초 간격으로 checkpoint한다. 앱 중단 시 완료 대기는 최대 두 번의 350ms로 제한한다. 강제 종료 복구 범위는 디스크에 완료된 마지막 스냅샷이다.

앱 버전별 첫 시작 시 별도 StorageProbe 폴더에서 두 번의 쓰기와 손상 파일의 백업 복구를 실행하고 로그에 결과와 실제 교체 방법을 남긴다. 이후 시작은 통과 marker를 읽으며 로그에 cached previous probe로 구분한다.

## 재현 명령

이 프로젝트를 연 Unity Editor를 닫고 프로젝트 루트에서 실행한다. 기존 Quest2OpenXR Editor는 별도 프로젝트이므로 그대로 둘 수 있다.

```powershell
.\tools\Verify.ps1 Setup
.\tools\Verify.ps1 EditTests
.\tools\Verify.ps1 PlayTests
.\tools\Verify.ps1 Build
```

각 단계의 종료 코드와 docs/evidence 로그를 확인한다. 테스트 스크립트는 발견한 테스트가 0개여도 실패로 처리한다. 최종 APK는 일반 로컬 테스트용 서명이며 배포용 사용자 키와 Competition 채널 검증은 아직 진행하지 않았다.
