# GX10과 Quest의 읽기 전용 관절 표시

Quest에서 **Live monitor**를 누르면 패스스루로 책상을 보면서 GX10의 Follower 관절을 관찰한다. **Switch side**로 실물을 가리지 않는 쪽에 비교 모델을 놓을 수 있다. 관절 수신이 끊겨도 Live 화면에 머무는 동안 패스스루는 계속 동작한다. **Recorded run**은 앱에 동봉된 과거 rollout을 연다. 기본 Simulation과 기록 재생은 오프라인으로 동작한다.

## 장치와 좌표

GX10은 `/dev/so101_follower`의 USB 식별자 5AA9017076을 확인한다. 전용 환경은 feetech-servo-sdk 1.0.0과 pyserial 3.5를 사용한다. READ 패킷 허용 목록, 포트 사용 여부 검사와 배타적 열기를 적용한다. 활성 시리얼 소유자가 있으면 관찰 요청에 unavailable을 반환한다.

다섯 회전 관절은 shoulder_pan, shoulder_lift, elbow_flex, wrist_flex, wrist_roll 순서의 rad다. 그리퍼는 교정 범위 안에서는 percent, 밖에서는 원시 encoder ticks로 표시한다. 모델·교정·매핑 식별자가 앱의 프로필과 일치해야 자세를 갱신한다. 실물 측정 한 자세에서 TCP 위치 차이가 약 33.9cm여서 화면에는 **Model unaligned**를 표시한다. 화면의 jaw는 모델 기준 자세에 둔다.

## 통신

- GX10의 `192.168.50.27:48710/udp`에 명시적으로 관찰을 요청한다. 이 설치에서 확인한 Quest 주소는 192.168.50.215, 개발 PC 주소는 192.168.50.204다. 접속 주소는 Resources/SO101/live-host.json에 있다.
- 요청 형식은 ASCII `OBS1 <32자리 관찰 세션 식별자> <증가하는 요청 번호>`다. GX10은 등록한 IP의 이 요청에 JSON으로 응답한다.
- 응답에는 protocolVersion 1, 관찰 요청 식별자, 로봇 ID, 수집 세션 ID, 증가하는 sequence, 부팅별 monotonic clockDomain, 읽기 시작·종료 시각, 획득 후 경과 시간, 모델·교정·매핑 ID, 관절 스키마, qMeasRad와 gripperPercent가 있다. 최초 수집 중이면 waiting, 읽기 실패 시 unavailable을 표시한다.
- 수집기와 소켓 수신기는 독립적으로 동작한다. 발행기는 최신 프레임 한 개만 보관하고 Unity 수신기도 한 프레임만 넘긴다. 명목 주기는 10 Hz다. 관찰 요청이 1.5초 동안 없으면 수집기에서 포트를 반환한다.
- 정상 프레임은 기존 `measured` 형식을 사용한다. 엔코더 읽기·교정 식별자는 유효하고 위치만 저장 범위를 벗어나면 `measured_outside_range`와 `outsideRangeJoints`에 해당 채널 이름을 보낸다. Quest는 이 경우에도 측정 각도로 모델을 갱신하고 **Outside range**와 별표를 표시한다. 그리퍼가 범위 밖이면 `gripperPercent`는 null이며 `gripperTicks`에 원시값이 들어간다. 오류 상태 비트, 교정 불일치, 잘못된 측정과 포트 충돌은 계속 거부한다. 이전 수신기는 새 종류를 처리하지 않는다.
- Quest는 발행기에서의 데이터 나이, 획득 구간, 이번 요청의 왕복 시간과 로컬 수신 이후 경과 시간을 합쳐 0.75초를 넘는 프레임을 오래된 것으로 처리한다. 서로 다른 기기의 시계를 직접 빼지 않는다. 중복·역순·종료된 세션의 프레임은 자세를 갱신하지 않는다.
- 수신이 멈추면 마지막 유효 자세를 고정하고 **State stale**을 표시한다. 앱 중단 시 관찰을 종료한다. 복귀 후 **Reconnect**로 새 관찰 세션을 시작한다. Live 연결 권한과 명령 큐는 저장 대상에 포함하지 않는다.

## GX10에서 실행하기

현재 발행기의 PID·로그 경로는 `/home/chanseok/workspace/ghostlab-so101/reports/observer-current.json`에 있다. 이 발행기는 사용자가 설치한 시스템 서비스로 등록하지 않고 사용자 프로세스로 실행한다. GX10 재부팅 후 다시 시작하는 명령은 다음과 같다.

```bash
cd /home/chanseok/workspace/ghostlab-so101
.venv/bin/python -u telemetry/observe.py --bind 192.168.50.27 --peer 192.168.50.215 --peer 192.168.50.204
```

Quest 또는 PC의 DHCP 주소가 바뀌면 실제 주소를 확인해 peer 목록을 갱신한다. 진단 소스와 테스트는 배포 소스의 tools/so101/bridge에 있다.
