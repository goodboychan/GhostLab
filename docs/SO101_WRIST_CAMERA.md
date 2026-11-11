# OpenMV 손목 영상

Quest 2에서 **Live monitor → Wrist camera**를 누르면 실물과 가상 팔 옆에 손목 영상이 열린다. **Hide camera**로 닫는다. **Switch side**를 누르면 가상 팔과 영상 패널의 좌우 위치가 바뀐다. 다른 작업으로 이동하거나 헤드셋을 벗으면 영상 연결이 닫힌다. 화면에 새 프레임이 0.75초 안에 도착하지 않으면 마지막 이미지를 숨긴다.

손목 카메라는 OpenMV AE3, 펌웨어 5.0.1, USB VCP 일련번호 `085e070000000000`이다. GX10에서 `/dev/serial/by-id/usb-OpenMV_OpenMV_Camera_085e070000000000-if00`로 식별한다. Follower의 시리얼 포트와 C922 비디오 장치는 이 서비스에서 열지 않는다.

GX10은 neubius에서 사용하던 QVGA 320×200 RGB565 설정을 사용한다. 노출은 10ms, 게인은 18dB이고 화이트밸런스 게인은 (4.67, 0, 4.39)다. 첫 연결은 OpenMV Protocol V2로 RAM에 캡처 프로그램을 올린다. 이후에는 이름이 `glwrist1`인 채널로 캡처를 열고 닫는다. USB를 뽑거나 펌웨어를 재시작하지 않고 같은 프로그램으로 영상을 다시 열 수 있다. GX10으로부터 갱신이 없으면 카메라의 캡처 루프는 2.5초 안에 대기 상태로 돌아간다. [OpenMV 프레임 스트리밍](https://docs.openmv.io/dev/openmvcam/tutorial/tools/openmv-py/streaming-frames.html) · [OpenMV 채널 API](https://docs.openmv.io/v5.0.1/openmvcam/tutorial/protocol/channels/named-channels.html)

영상 서버는 `192.168.50.27:48711/TCP`에서 명시적으로 등록한 Quest·PC 주소만 받는다. Quest가 최신 JPEG 하나를 요청할 때마다 호스트에서 측정한 프레임 나이와 순번을 같이 보낸다. Quest는 초당 약 10번 요청하며, 표시 대기열에는 최신 프레임 하나만 둔다. 위치 데이터와 영상은 독립적으로 도착한다. 두 데이터가 정밀하게 동기화됐다는 가정은 사용하지 않는다.

현재 GX10 영상 서비스의 PID와 로그는 `~/workspace/ghostlab-so101/wrist/current.json`에 있다. 호스트 재부팅 뒤에는 다음 프로젝트 전용 명령으로 다시 열 수 있다.

```bash
cd ~/workspace/ghostlab-so101/wrist
.venv/bin/python -u wrist_camera.py --bind 192.168.50.27 --peer 192.168.50.215 --peer 192.168.50.204 --peer 127.0.0.1
```

USB 포트를 다른 프로그램이 쓰면 패널에는 **Camera in use**가 표시된다. 화면을 닫으면 서버는 요청 만료 후 USB를 반환한다. 센서·USB 접근 장애가 계속될 때에는 `current.json`의 로그와 해당 OpenMV의 by-id 경로를 확인한다.

실제 Quest 2에서 320×200 영상을 199장 표시했고 표본 구간의 갱신 속도는 초당 9.95장이었다. [기기 검증](evidence/Quest2-0.2.6-wrist.json)
