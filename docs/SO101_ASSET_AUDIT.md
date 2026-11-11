# SO-101 S0 자산·시간·모델 감사 — 2026-11-07 KST

실제 GX10의 기존 파일을 읽어 로컬로 복사하고 오프라인 리소스를 생성했다. 로봇·카메라 포트는 열지 않았다. 현재 로봇 연결 호스트는 GX10이며, 아래 기록의 **과거 수집 호스트**는 Jetson이다.

## 선택한 기록

- 원본: `/home/chanseok/edgeqgate_data/episode_bundle/rollout_main012_1008_004335/trajectory.csv`
- 종류: 기존 ACT 정책 rollout. Leader로 새로 녹화한 시연이나 합성 fixture가 아니다.
- 1,797개 행, `t_wall_s` 0부터 59.9751초. 모든 frame_index 연속, 시간이 엄격히 증가하고 두 채널의 값이 유한함을 검사했다.
- 원본 CSV·episode.json·작성 코드·URDF·메시·교정 파일의 절대 경로와 SHA-256은 `source/source-manifest.json`에 있다. 배포 소스의 원본 아카이브는 `tools/so101/importer/source.zip`이다.
- 사용자 소유 작업공간 자산을 요청된 로컬 앱 개발에 사용하는 범위다. 기록 번들 자체의 별도 공개 데이터 라이선스는 확인하지 않았으며 외부 공개 배포 권한 검증을 완료했다고 주장하지 않는다.

## 채널 의미: 메타데이터와 코드가 다름

검토 코드: `neubius/scripts/so101_trial.py`, 저장소 리비전 `7fa75fe477a9aa8608f5dcbfd8d804c96dbc8e02`.

- 200행: `state_of()`는 `get_observation()`의 여섯 `.pos`를 순서대로 읽는다.
- 201행: `send(a)` 내부에서 `np.clip(a, lo, hi)`를 계산해 `robot.send_action()`에 넘기지만 반환값은 저장하지 않는다.
- 238~239행: `tick.append(perf_counter - t0)` 뒤에 관측을 읽는다.
- 250~253행: 정책 chunk의 값을 선택하고 경계 blend를 적용한 뒤 `send(a)`를 호출한다.
- 256행: **클리핑 전 변수 `a`**를 `actions`에 넣는다.
- 310행: `state=S, action=A, tick_s=tick`을 저장한다.

`episode.json`에는 action이 clipped command라고 적혀 있으나 위 코드와 일치하지 않는다. 또한 수집 당시 코드의 고정 리비전과 CSV 변환 코드가 번들에 연결되어 있지 않다. 따라서 앱에서는 **Recorded target — meaning unverified**로 표시하고 `targetSemantic=RecordedTargetUnverified`를 사용한다. `q_cmd`나 원래 계획 전체 `q_plan`을 만들어 채우지 않는다. 실제 전송값이나 정량 추종 오차로 소개하지 않는다.

관측은 같은 행의 목표 전송 **이전**이다. CSV의 `t_wall_s`는 `perf_counter` 기반 step 시작 상대 시각이며 정확한 센서 측정·명령 발행 시각이 아니다. 절대 시각·프로세스 시작/부팅 식별자는 원본에 없다. 그래서 `clockDomain=recording-relative-perf-counter-loop-start`, 절대 시각 불명으로 기록한다. 다른 기기의 시계와 빼서 end-to-end 지연을 계산하지 않는다.

## 재생과 보간

- 팔의 다섯 채널은 원본 degree에서 rad로 변환한다. 원본 CSV를 보존하고 그리퍼 0~100 채널은 별도 percent로 유지한다.
- 원본 시간 간격 중앙값은 0.0333초, 최댓값은 0.1417초다. 영상 nominal30fps 시간은 재생 기준으로 쓰지 않는다.
- 표시용 보간 임계값은 실제 중앙값의 3배인 **0.0999초**다. 측정은 짧은 유효 구간만 선형 보간하고, target은 확인 가능한 짧은 구간에서 이전 기록값을 유지한다.
- 0~0.1417초는 임계값을 넘는 원본 간격이므로 gap으로 표시한다. 임의로 중간 측정값을 추가하지 않는다. 이 임계값은 표시 정책이며 센서 정확도나 실시간 성능의 보증이 아니다.
- episode 메타데이터의 과거 성공 기록은 보존하지만 이번 작업에서 영상을 독립적으로 검토하지 않았다. 앱의 물체 결과는 `Unknown`이며 관절 재생에 맞춰 가상의 물체를 붙이지 않는다.

## 모델과 아직 검증되지 않은 매핑

- 원본 모델: `TheRobotStudio/SO-ARM100`, 리비전 `a758567c3978dfeefe282ede0500085a48fe8f78`.
- URDF: `Simulation/SO101/so101_new_calib.urdf`, SHA-256 `3a65d2d35e68a8d2f0c2cc176d19b884506543c93ba72980145b80abe276022c`.
- Apache-2.0 라이선스 원문과 출처를 Unity `Resources/SO101/Attribution.txt`에 포함했다.
- 원본 URDF의 모든 링크·관절 origin/axis/limit·시각 메시 변환을 보존한다. binary STL은 바이트를 바꾸지 않고 `.bytes` 확장자로 복사했다. 메시 좌표는 미터이며 Unity 축 변환은 표시 경계에서 수행한다.
- 고유 메시 삼각형 322,564개, 반복 시각 메시까지 한 로봇 398,884개다. 실기기 렌더링 비용은 아직 측정하지 않았다. target은 같은 FK의 선/관절 표시로 그려 고해상도 메시 두 벌을 피할 수 있다.
- upstream README는 new calibration 영점을 관절 범위 중간으로 설명한다. LeRobot의 팔 degree 표현과 **명목상 동일 부호·제로의 rad**로 표시하지만 실제 자세·축·TCP 일치는 아직 미검증이다.
- S0 자산을 가져온 뒤 Follower 전원을 켜고 S1 읽기 검사를 수행했다. 모터 6개의 모델 번호, 영점 오프셋과 최소·최대값이 GX10의 교정 파일과 일치했다. 실물 기준 자세와 URDF의 축·TCP 정합은 아직 실측이 필요하다. 원문은 docs/evidence/Follower-powered-read.json에 있다.
- 과거 `twin_calibration_v6` 등 실험적 offset은 사용하지 않았다.
- upstream URDF에는 그리퍼 percent 변환이 없다. 초기 S0에서는 움직이는 jaw를 0rad에 두었다. 현재 표시에는 Neubius의 실측 개방량 기준을 사용하며, 원본 CSV와 각 샘플의 percent/ticks는 그대로 보존한다. [현재 매핑과 측정 범위](SO101_MAPPING.md)

## 재현

`import_s0.py`는 Python 표준 라이브러리만 사용한다.

```text
python3 import_s0.py --source source --output <GhostLab/Assets/GhostLab/Resources/SO101>
python3 -m unittest -v test_import_s0
```

source manifest와 고정 모델·교정 해시가 맞지 않으면 중단한다. 시간 역전·비유한 값·프레임 누락·잘못된 STL 구조/단위를 거부한다. 채널의 빈 값은 0으로 바꾸지 않고 해당 채널을 absent로 유지한다.

S0 실제 기록과 가져오기 기반은 준비됐지만, 실제 자세 매핑(R02), Quest에서 한 손 기록 검토(R03/R16), 성능 및 사용자 관찰은 별도 결과로 관리한다. 이 자산만으로 S0 전체 수용 기준이나 S1을 완료로 표시하지 않는다.
