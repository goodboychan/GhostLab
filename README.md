# GhostLab

GhostLab은 앉아서 손으로 로봇 동작을 기록하고 검토하는 Quest 작업대다. **Live monitor → Record 20s**로 Follower 관절을 기록하고 **Review clip**으로 바로 다시 본다. **Recorded run**은 헤드셋에 저장한 최근 클립과 앱에 포함된 약 60초짜리 실제 SO-101 예제를 오프라인으로 재생한다. DemoArm의 운반 높이 편집은 Simulation에서 사용할 수 있다.

Unity 6000.3.28f1에서 이 프로젝트를 열고 GhostLab 메뉴의 씬 설정과 Android APK 빌드를 사용한다. 시작 씬은 Assets/GhostLab/Scenes/GhostLabMain.unity다.

현재 버전은 **0.6.0/versionCode 16**이다. **Try motion notes**에서 동봉된 실제 기록의 영어 설명을 집으면 원본 시점으로 이동하고 해당 관절을 강조한다. **Replay moment**는 그 주변만 느리게 재생한다. **Saved reviews → Save range**로 개인 검토를 보존하며, 페어링된 GX10에서는 새 구간에 Meta 설명을 생성한다. **Meta loop**는 12초짜리 가상 그리기 예제다. [기록·재생 조작](docs/SO101_CLIPS.md) · [평가자 첫 실행](docs/JUDGE_FIRST_RUN.md)

Quest 2의 Live 화면은 흑백 패스스루를 사용한다. **Wrist camera**로 OpenMV 영상을 열고 **Hide camera**로 닫는다. **Switch side**는 비교 모델과 영상 패널의 좌우 위치를 바꾼다. **Outside range**에 표시된 관절도 유효한 측정값은 계속 갱신된다. [손목 영상 사용과 GX10 구성](docs/SO101_WRIST_CAMERA.md)

원하는 정면을 바라보고 **Recenter**를 집었다 놓으면 작업대가 그 방향에 놓인다. Recorded run에서는 Details 본문 오른쪽에 독립된 버튼으로 배치했다. 시야 밖의 작업대는 **Find table**로 찾는다. 관찰을 중단한 뒤에는 **Connect to record** 또는 **Reconnect**로 연결을 다시 시작한다. 기록 중 수동 중지는 별도 **Stop & save** 버튼을 사용한다.

회사 Quest 3용 패키지는 상위 폴더의 `GhostLab-Quest3-FirstUse-0.6.0.zip`이다. 오프라인 예제로 진행할 수 있고, 내부 APK와 설치본 해시 검증, 참가자용 과제 한 문장과 관찰 양식을 포함한다. [설치·시험 안내](tools/quest/START-KO.txt) · [0.5.1 도입 전 기준](docs/BASELINE_0.5.1_BEFORE_MOTION_NOTES.md)

APK는 Builds/GhostLab.apk, 입력 소스와 APK 해시는 docs/evidence/build-info.json에 있다. 상위 폴더의 Open GhostLab.cmd로 정확한 Editor를 열 수 있으며, tools/Verify.ps1로 검사와 빌드를 재현한다. GhostLab-source.zip은 Assets/Packages/ProjectSettings, 도구·문서·라이선스를 포함하며 Library/Temp와 APK를 제외한다.

- [Windows 구성과 실제 버전](docs/SETUP_WINDOWS.md)
- [구현 결정과 DemoArm 기하](docs/DECISIONS.md)
- [현재 상태](docs/STATUS.md)
- [SO-101 모델·관절 대응](docs/SO101_MAPPING.md)
- [GX10 관찰 프로토콜](docs/SO101_PROTOCOL.md)
- [SO-101 검증 결과](docs/SO101_TEST_RESULTS.md)
- [실행한 검증과 미검증 항목](docs/TEST_RESULTS.md)
- [제출 체크리스트와 영어 설명](docs/SUBMISSION_CHECKLIST.md)
- [제공 PRD](docs/GHOSTLAB_PRD.md)
- [사용 자산과 라이선스](THIRD_PARTY_NOTICES.md)

DemoArm은 직접 정의한 가상 모델이다. 상완·전완·말단 길이는 각각 0.29m, 0.28m, 0.06m이고 어깨 원점은 (0, 0.09, 0)다. 고정 yaw·roll과 tool pitch -π/2를 사용하며, 한 수직 평면의 고정 음의 팔꿈치 분기 해석 IK로 운반한다. 관절 한계·프록시·검사 범위와 접촉 예외는 DECISIONS에 기록했다.
