# 동작 설명 도입 전 GhostLab 상태

2026년 11월 11일 KST, Quest 2에 설치해 검증한 **0.5.1 / versionCode 15**를 기준으로 기록했다. Unity 6000.3.28f1, OpenXR, URP Forward, Vulkan, 4× MSAA를 사용한다.

## 사용자가 할 수 있는 일

| 화면 | 0.5.1의 동작 |
| --- | --- |
| Live monitor | GX10의 SO-101 Follower 관절과 집게 개방량을 읽어 실물 옆에 가상 팔을 표시한다. OpenMV 손목 영상을 열고 최대 20초의 관절 기록을 로컬에 저장한다. |
| Recorded run | 헤드셋에서 측정 기록과 동봉 예제를 재생한다. 흰 시간 손잡이로 탐색하고 시작·끝·배속을 선택한다. 주황 점은 모델로 계산한 집게 끝이다. |
| Saved reviews | 태그, 구간, 저장 시점, 속도, 원본 클립 ID, 정지 자세를 표시한다. 카드를 열면 원본 클립의 해당 설정과 시점으로 복귀한다. 최근 클립이 교체돼도 보관된 원본을 연다. |
| Meta loop | 241개 가상 관절 자세로 12초간 메타 모양을 그린다. Quest 2에서 고리가 닫혔고 저장 시각이 12.0초였다. |

0.5.1 카드 파일은 스키마 1이다. 자세 미리보기는 저장 시각의 관절로 계산한다. 설명 문장, 문장에 연결한 시각, 외부 모델 응답을 저장하는 필드는 없었다. 시간 이동은 타임라인, 앞뒤 5초, Restart, 카드 복원으로 제공했다. [기록·재생 사용 방법](SO101_CLIPS.md)

## 재현 기준과 검증 범위

- 동결한 APK의 SHA-256은 `894ce139b1d3cc6a87daa02d02f78fe486fba580b9b461b98fdb19a5b467e246`이다. 소스 ZIP의 SHA-256은 `caab84e78502a3dbd5ee2fc0016975ccf737e134bf6f73e56d7af364ffc709dc`다. EditMode 74개, PlayMode 18개가 통과했다. [빌드 기록](evidence/build-info-0.5.1.json)
- 실제 Share 카드는 19.94초·199개 표본의 원본에서 2.79–12.25초, 시점 7.58초, 0.25배속을 복원했다. 이 원본 파일의 설치 전후 SHA-256은 `c647bc1ceec804ce6b0acab6cbdab068b3b4ad4e00737f978b3aeaf72cf0c9bc`다. [기존 카드 검증](evidence/Quest2-0.4.2-review.json) · [설치 전후 대조](evidence/Quest2-0.5.1-meta-loop.json)
- 실물 F 자세 재측정에서 집게 끝의 3차원 차이는 18.23cm였다. 관절 변화는 센서에서 읽고 집게 끝 위치는 모델 추정으로 표시했다. [실측 기록](evidence/SO101-0.5.0-F-recheck.json)
- 5분 렌더링 측정은 0.5.0에서 진행했다. 300초 중 앱 보고 207개, 평균 71.69 FPS, GPU p95 6.36ms였다. 회사 Quest 3 첫 사용자 시험과 Competition 채널 설치 확인은 대기 중이었다. [성능 기록](evidence/Quest2-0.5.0-five-minutes.json)
