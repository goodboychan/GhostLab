# SO-101 검증 기록

## 0.5.1 · 메타 루프

12초 시뮬레이션의 241개 관절 자세와 각 자세 사이의 240개 중간 시점을 검사했다. 목표 고리와 모델 고정 집게 끝의 최대 거리는 가상 공간에서 0.22mm 이내였다. 시작과 끝의 관절 자세는 같다. 기존 19.94초 실물 클립과는 서로 다른 소스를 사용한다. [시뮬레이션과 기기 검증](evidence/Quest2-0.5.1-meta-loop.json)

## 0.5.0 · 2026-11-11 KST

GX10에서 안정된 F 자세 16개 표본을 읽었다. 모델 끝점은 동일 기준의 실측보다 앞쪽으로 16.60cm 짧고, 왼쪽으로 1.47cm 더 나갔고, 7.40cm 낮았다. 세 축 거리 차이는 18.23cm다. [원본 관절과 실측 기준](evidence/SO101-0.5.0-F-recheck.json)

0.4.2와 0.5.0에서 같은 199개 관절 표본으로 세 자세와 30초 장면을 렌더링했다. 전후 900프레임의 시각과 모델 TCP 좌표를 기록한 파일의 SHA-256이 일치한다. 헤드셋 광학 비교와 별도로, 이 비교는 카메라·구도·시간을 고정한 Unity 화면을 사용했다. [비교 파일 및 해시](evidence/Render-0.5.0-comparison.json)

| Quest 2, 동일 소스의 첫 30초 | 평균 FPS | GPU p50 / p95 (ms) | stale 합계 |
| --- | ---: | ---: | ---: |
| 0.4.2, 4× | 72 | 4.77 / 5.45 | 1 |
| 0.5.0, 2× | 72 | 4.01 / 4.32 | 0 |
| 0.5.0, 4× | 72 | 5.81 / 5.92 | 0 |

0.5.0의 실제 눈 렌더 타깃에서 각각 2×·4×를 읽었다. 세 시험은 같은 구간을 0.25×로 처음부터 재생했다. 기존 빌드에서는 중간에 타임라인 탐색, 새 4× 빌드에서는 Details 조작이 있었다. 최종 4× 빌드의 별도 5분 통계는 첫 30초도 포함한다. 300초 중 207개의 앱 보고, 평균 71.69 FPS, GPU p95 6.36ms, stale 27개였고 94초의 보고 공백 직후 16 FPS가 관찰됐다. 회사 Quest 3와 Competition 채널 설치는 미검증이다. [Quest 2 비교](evidence/Quest2-0.5.0-render.json) · [5분 원시 표본](evidence/Quest2-0.5.0-five-minutes.csv)

## 0.4.0~0.4.2 · 2026-11-10 KST

**위치와 집게.** GX10에서 여섯 자세를 읽고 사용자가 같은 기준으로 고정 집게 끝을 측정했다. 네 자세로 표시용 영점을 보정했다. 독립 검증 E/F에서 거리 오차는 각각 22.90→7.63cm, 28.52→19.05cm였다. 원본 관절각과 전송 단위는 보존한다. 별도 작업대 촬영에서 집게의 닫힘·중간·열림을 확인했다. [측정과 한계](SO101_MAPPING.md)

**검토 저장.** 0.4.0의 실제 클립에 Share 태그를 저장했다. Wi-Fi를 끈 상태로 앱을 새로 열어 2.7948~12.2516초 구간, 7.5806초 시점, 0.25배속을 복원했다. 0.4.1에서 최근 슬롯 두 개가 새 클립으로 교체된 뒤에도 원본 199개 샘플과 Share 카드가 남았고, 착용자와 기기 세션에서 예전 카드를 다시 연 것을 확인했다. [기기 기록](evidence/Quest2-0.4.2-review.json)

**실제 화면과 중단.** 작업대 앞쪽의 흰 타임라인을 착용자가 확인했다. 0.4.0에서 Details를 가리던 Recenter는 0.4.1에서 본문 오른쪽에 따로 배치했다. 착용자는 Recenter를 눌러도 마지막 데이터 설명까지 보인다고 확인했다. 같은 빌드에서 헤드셋 중단으로 저장된 클립은 0.70초/8샘플이고, 다음 기록은 19.98초/200샘플이며 손목 roll 변화 폭은 약 11.0°였다. 0.4.2에서는 연결이 끊긴 상태에서 시작 자리의 Connect to record로 다시 측정을 받고, 다음 핀치로 기록한 뒤 별도 Stop & save에서 3.52초/36샘플을 수동 저장했다. [검증 기록](evidence/Quest2-0.4.2-review.json)

**재현과 기기 범위.** 0.4.2 EditMode 74/74, PlayMode 16/16. 파일 슬롯 교체, 카드 복원, 중단된 드래그, 기록 중 중단, Recenter와 Details의 시야 분리, 재연결과 별도 중지 버튼을 검사했다. 회사 Quest 3용 ZIP 안의 스크립트를 실제로 사용해 Quest 2에서 설치와 SHA-256 일치를 확인했다. Quest 3 첫 사용자 시험은 회사 기기에서 진행할 항목이다. [Test XML](evidence/PlayTests-0.4.2.xml) · [회사 시험 안내](../tools/quest/START-KO.txt)

**Quest 2 성능.** 최종 빌드를 착용한 301.05초 측정에서 Meta VrApi의 GhostLab 보고가 297개 있었다. 표시 주사율은 72Hz, 앱 FPS는 평균 71.98·중앙값 72·최저 60이었다. 앱 GPU 시간은 중앙값 4.58ms, p95 5.03ms였다. 보고된 stale 프레임 합계는 20개다. 첫 번째 5분 실행에서는 90초만 앱 지표를 받았고 이후 착용 측정을 별도로 수행했다. [결과](evidence/Quest2-0.4.2-five-minutes.json) · [전체 CSV](evidence/Quest2-0.4.2-five-minutes.csv) · [Meta 지표 정의](https://developers.meta.com/horizon/documentation/native/android/ts-logcat-stats/)

## 0.3.0 · 2026-11-10 KST

Quest 2가 GX10의 SO-101 측정 199개를 19.94초 동안 기록했다. 사용자가 팔을 움직이며 저장했고, 검토 화면에서 타임라인을 옮길 때 가상 팔과 끝 위치 표시가 함께 따라왔다. 초기 0.3.0에서 기록한 파일을 최종 빌드로 다시 열었다. [실제 기록](evidence/Quest2-0.3.0-captured-clip.json) · [기기 로그](evidence/Quest2-0.3.0-live-capture.log)

Wi-Fi를 끄고 GX10 경로가 없는 상태에서 최종 빌드를 새로 실행했다. 앱이 같은 기록을 복원했고 손으로 2.80~12.55초 구간과 0.25배속을 선택했다. 사용자는 끝에서 멈추고 동봉 예제도 열린다고 확인했다. 시험 후 Wi-Fi를 복원했다. 재생 중 약 22초간 수집한 앱 프레임 간격은 평균 약 13.92ms, 각 측정 구간의 p95는 14.07~14.11ms였다. EditMode 71/71, PlayMode 12/12 통과. [요약](evidence/Quest2-0.3.0-record-review.json) · [오프라인 재생 로그](evidence/Quest2-0.3.0-offline-replay.log)

## 0.2.2 · 2026-11-07 KST

PRD v1.2, GhostLab 0.2.2/versionCode 5, Unity 6000.3.28f1, Quest 2, GX10 직접 연결 구성을 사용했다. 기기에서 확인한 설치 APK의 SHA-256은 `96c31632f4d83b0afbfb70e4850a2ea4f6ca93149264c38506852d8abce1326b`이다.

| 검증 | 결과 및 범위 |
| --- | --- |
| Unity 자동 검증 | EditMode 65/65, PlayMode 8/8. 실제 작업대 씬에서 합성 손 입력과 로컬 UDP fixture로 재생·탐색·만료·재연결·좌석 복귀·세 화면의 정면 배치를 검증했다. |
| R01 자산 | 실제 rollout 1개, 1,797행, 59.9751초. 가져오기 테스트 6/6. 기록·모델 출처와 해시는 SO101_ASSET_AUDIT.md에 있다. 공개 배포용 데이터 권리는 별도 확인 대상이다. |
| R02 모델 정합 | 좌표·축 회전 계산 검증. 실제 모터 6개의 모델 번호와 EEPROM 교정값은 일치했다. 현장 실측 자세 한 곳에서 TCP의 절대 위치는 일치하지 않았다. |
| R02 관절 방향 | 사용자가 Pan, Lift, Elbow, Wrist, Roll 다섯 축에서 실물과 같은 회전 방향을 확인했다. Pan·Lift·Elbow의 GX10 변화 폭은 각각 52.5°, 48.6°, 36.8°였다. 손목 두 축은 현장 관찰로 확인했고 축별 수치 표본은 확보하지 않았다. [관절별 기록](evidence/Quest2-0.2.2-live-joint-directions.json) |
| R02 그리퍼 | 집게 개방량은 0.8%에서 30.8%로 바뀌었고, 움직이는 집게 메시는 URDF 기준 각도에 고정돼 있다. 같은 받침 자세에서 Pan 출력축 기준 실측은 앞 40cm·오른쪽 약 4cm·위 16cm였다. 모델은 앞 20.3cm·오른쪽 6.3cm·아래 11.5cm였다. 오른쪽이라는 사용자 기억을 적용한 3차원 차이는 약 33.9cm다. [그리퍼 측정 근거](evidence/Quest2-0.2.2-live-joint-directions.json) |
| R03 기록 재생 | Editor 실제 씬에서 손 버튼·Play/Pause·seek·Restart·중단·재개 검증. Quest 2에서 같은 번들 로드 확인. 헤드셋 손 입력으로 전체 기록 검토는 대기. |
| R04/R14 의미 | 원본 측정과 의미 미확정 목표를 구분한다. 긴 결측 구간을 비워 두고 관절값 기반 모델 자세를 표시한다. 그리퍼 percent와 실제 물체 결과를 별도로 취급한다. |
| R05/R06 분리 | 기록과 Simulation의 초안·커서 전환 및 cold restore 검사. P0와 S0는 로컬 파일로 재생한다. 케이블 분리·오프라인 실기기 전체 흐름은 대기. |
| R07 관찰 전송 | 실제 PC 요청 24개 중 23개가 측정 프레임, 1개가 초기 대기 응답이었다. 시간 초과 0. Quest Android 셸 요청 4개 중 3개가 측정 프레임이었다. 기기 간 지연으로 환산하지 않았다. |
| R07 앱 수신 | Quest 2의 0.2.1에서 오른손으로 Live monitor를 선택한 뒤 실제 프레임이 Live 상태로 수락됐다. 세션 ID `7b0b60bd96bb409ebb2be9232424bd9b`가 GX10의 열기·닫기 기록과 일치한다. 중복·역순·만료·재연결은 로컬 fixture에서 검증했다. |
| R07 실물 움직임 표시 | Quest 2의 0.2.2에서 책상 위 Follower를 손으로 움직였다. 앱이 수신한 구간의 시작과 끝에서 GX10의 팔꿈치 각도는 −23.7°와 −54.5°였다. Quest는 같은 세션에서 195개 프레임을 수락했고, 사용자는 화면 속 팔꿈치와 Elbow 숫자가 함께 움직인 것을 확인했다. [실기기 검증 기록](evidence/Quest2-0.2.2-live-follower-elbow.json) |
| R08 읽기 | GX10에서 실제 6개 모터의 완전한 샘플 3개를 읽었다. 쓰기 차단·단위 변환·관찰 lease 등 테스트 11/11. 개발 PC 관찰 종료 후 fuser에서 시리얼 소유자가 없음을 확인했다. |
| R13 저장 | 첫 0.2.0 설치 후 Higher Obstacle의 완료 표시가 풀린 파일을 관찰했다. 두 초안과 이력을 비교한 뒤 정상 v1 백업을 복구했다. 별도의 cold restore에서 두 완료 상태와 10.5초를 모두 확인했다. 0.2.1 설치 후에도 같은 두 완료 상태를 확인했다. |
| R16/R17 화면·기기 | 사용자가 Quest 2에서 작업대가 보인다고 확인했다. 0.2.2 앞 메뉴의 Recenter가 사용자가 원하는 정면으로 작업대를 배치했다. 오른손 입력 두 번과 두 배치 좌표가 기기에 기록됐다. 5분 성능과 Quest 3/3S는 Not run. |
| S2/S3, R09–R12/R15 | 물리 재생, 새 계획 구동, 정지·watchdog 실기기 시험은 Not run. |

## 근거 파일

0.2.6에서는 Quest 2에서 **Wrist camera**를 눌러 실제 OpenMV 영상을 봤다. 사용자가 영상에서 손 움직임을 확인했고, 앱은 닫히기 전까지 320×200 프레임 199장을 표시했다. 표시 로그 간격으로 계산한 속도는 초당 9.95장이었다. 영상과 함께 같은 세션의 관절 측정도 계속 수신했다. EditMode 67/67, PlayMode 11/11, GX10 카메라 테스트 2/2를 통과했다. 두 번의 독립적인 PC 수신과 Quest 사용이 끝난 뒤 OpenMV 시리얼 포트가 반환된 것도 확인했다. [Quest 실기기 기록](evidence/Quest2-0.2.6-wrist.json) · [PC 재연결](evidence/PC-GX10-0.2.6-wrist.json)

0.2.5에서 Quest 패스스루와 GX10의 관절 측정을 함께 시험했다. 사용자는 흑백 실물 화면과 가상 팔을 함께 봤고 최종 빌드에서 Live joints와 모델을 확인했다. 범위 경고가 나타난 두 번째 연결은 프레임 508개를 수락했다. EditMode 67/67, PlayMode 10/10, GX10 관찰 테스트 13/13이 통과했다. 0.2.3의 검은 화면을 일으킨 Android 네이티브 공급자 누락은 0.2.4에서 고쳤으며 이후 빌드는 APK에 공급자가 없으면 실패한다. [실기기 로그](evidence/Quest2-0.2.5-live-room.log) · [실물 범위 경고 프레임](evidence/PC-GX10-0.2.5-range.json)

0.2.1 진단 중 GuardianDialogActivity가 전면에 올라왔고 GhostLab이 FOCUSED에서 VISIBLE로 전환됐다. 이후 사용자가 작업대를 볼 수 있다고 보고했고 실제 앱에서 Live monitor 손 선택이 기록됐다. [기기 진단 기록](evidence/Quest2-boundary-focus.json) · [Quest 앱의 실제 Live 수신](evidence/Quest2-0.2.1-live-app.log) · [0.2.2 정면 배치](evidence/Quest2-0.2.2-start.log)

- 실제 모터 읽기와 교정 비교는 [Follower-powered-read.json](evidence/Follower-powered-read.json)에 있다.
- LAN 수신은 [PC](evidence/PC-GX10-live.json)와 [Quest Android 셸](evidence/Quest2-S1-UDP.json)에서 각각 확인했다.
- 작업대 렌더링은 [Editor 캡처](evidence/Editor-recorded.png)다.
- Quest 0.2.1 실행·복원은 [실행 로그](evidence/Quest2-0.2.1-start.log)와 [저장 파일](evidence/Quest2-0.2.1-session.json)에 있다.
