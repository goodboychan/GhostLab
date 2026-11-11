# GhostLab 제출 확인

- [x] 로컬 Android APK와 SHA-256 기록 — docs/evidence/build-info.json
- [x] 정확한 Editor, package lock, 그래픽·Android 설정 고정
- [x] Quest 2 실행 결과와 Quest 3/3S Not run을 분리
- [x] Quest 2 왼손 단독 Lift Over 높이 편집·Preview·완료·저장 — 2026-11-07 사용자 보고 + 기기 로그/파일
- [x] Quest 2 오른손 단독 Try another→Higher Obstacle 편집·Preview·완료·저장 — 동일 증거
- [x] 두 완료 preset의 프로세스 재실행 후 재검사·데이터 보존 — 2026-11-07 ADB/로그/파일
- [x] 오른손 Reset/Undo, 헤드셋 복귀 후 Paused 확인과 명시적 Continue 후 완료 저장(0.1.0)
- [x] Show issue→Undo의 Preview 잠금 수정 및 실제 손 회귀·완료 저장(0.1.1)
- [ ] 왼손만 사용하여 두 프리셋 편집·미리보기·Undo·저장·재개
- [ ] 오른손만 같은 전체 흐름
- [ ] tracking loss와 앱 중단 후 의도치 않은 확정·자동 재생이 없음
- [ ] 케이블을 분리한 독립 실행
- [x] Quest 2의 5분 벽시계 구간을 측정하고 앱 보고 시간과 비활성 시간을 구분 [결과](evidence/Quest2-0.4.2-five-minutes.json)
- [ ] 좁은 팔걸이 의자와 첫 사용자 관찰 기록
- [x] 영어 자막, 실제 작업대·Quest 조작·저장 카드 복원을 담은 60.5초 MP4 제작
- [x] 자체 자산 출처, 폰트 라이선스, package lock과 47개 package notice 보존
- [ ] 실제 프로젝트 이력에 맞는 제출 분류 확인
- [ ] 사용자 계정의 Start / Developer Access / 참가 자격 확인
- [ ] Competition 채널 설치 링크와 손 입력 접근 확인
- [x] 0.5.0 Quest 2 촬영본과 설치 APK·동영상의 버전·해시 기록

0.5.0/versionCode 14의 실제 Quest 2 촬영은 `GhostLab-0.5.0-Quest-Demo.mp4`에 있다. 저장 카드, 구간 선택, 0.25배속 재생과 구간 끝에서 멈춘 장면을 담았다. `GhostLab-0.5.0-Render-Comparison.mp4`는 동일한 관절과 카메라를 사용한 Unity 전후 비교다. 회사용 ZIP은 `GhostLab-Quest3-FirstUse-0.5.0.zip`이며 직접 설치용 Android Debug 서명을 사용한다. Competition 채널 설치와 권한 확인은 미검증이다. [APK·영상 해시](evidence/Quest2-0.5.0-render.json)

0.5.1/versionCode 15의 `GhostLab-0.5.1-Meta-Loop.mp4`에는 같은 버전의 Unity 정면 시연과 실제 Quest 2의 0.25배속 재생을 표시했다. Quest 2에서 고리가 완성된 것을 착용자가 확인했다. [설치본·시연 영상](evidence/Quest2-0.5.1-meta-loop.json)

최신 직접 설치본은 **0.6.0/versionCode 16**, 트랙 제안은 **Productivity**다. 심사 안내에 “Pinch Try motion notes, then pinch either timestamp”를 넣는다. 실제 SO-101 기록, 손 입력, 해당 관절 강조, 검토 저장이 첫 실행에서 작동한다. 외부 심사자는 동봉된 Meta 예시를 오프라인에서 사용할 수 있다. 공개 HTTPS 서비스는 배포 준비까지 완료했다. Competition 채널 초대 URL, 다른 계정의 설치 시험, 공개 영상 링크와 실제 응모 Division은 제출 전에 확정할 항목이다. [영어 심사 안내](../tools/quest/JUDGE-EN.txt) · [오피스아워 적용과 첫 사용 시험](JUDGE_FIRST_RUN.md)

마감 정보는 제공 PRD의 기록이다. 외부 제출 전에 공식 규정과 계정 접근을 다시 확인한다. 이 프로젝트의 현재 로컬 구현 요청에는 외부 업로드·공개 제출이 포함되지 않았다.

## English product description

GhostLab records measured SO-101 motion on Quest and lets you revisit it on a virtual workbench. Scrub by hand to see the arm and modeled gripper-tip path together. Choose a range, slow it down and save a tagged review. The original clip stays available even after newer recordings replace the two recent slots. A real example runs offline on a fresh headset.

## English quick start

1. Put down the controllers. On a new headset, pinch **Review sample**.
2. Pinch the white timeline marker on the front edge of the bench. Watch the arm and orange estimated tip point move.
3. In **Review tools**, choose **Set start** and **Set end** at different times. Select **Speed 0.25x**, then **Controls → Play**.
4. In **Saved reviews**, choose a tag and pinch **Save range**. Open the card after restarting the app to recover the clip, range, playhead and speed.
5. **Details** opens the measured joint values and source information. **Recenter** has its own button beside the details panel.
6. With a physical Follower and GX10 connected, **Live monitor** reads joints and can show the wrist camera. A connection interrupted by a system menu can be restored with **Connect to record**. Start with **Record 20s** and use the separate **Stop & save** for a shorter take.
7. **Simulation** opens two virtual DemoArm tasks for hand-editing lift height and previewing obstacle clearance.
