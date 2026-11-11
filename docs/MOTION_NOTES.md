# 저장 구간의 동작 설명

**Saved reviews**에서 카드의 영어 문장이나 앞의 시각을 집으면 원본 클립, 저장 구간, 배속을 복원하고 해당 시점에 멈춘다. 집게·베이스·어깨·팔꿈치·손목 굽힘·손목 회전 중 근거가 된 부품을 3초간 강조한다. **Replay moment**는 앞 0.8초와 뒤 1.2초를 구간 안에서 0.25배속으로 재생한다. 기존 카드의 저장 시점과 배속은 유지한다.

## 설명과 저장

앱이 구간 안의 유효한 관절 표본에서 변화, 방향 전환, 일정한 개방량을 구한다. 유효하게 보간할 수 있는 구간 경계도 사용한다. 결측이나 기록 중단의 양쪽을 한 동작으로 잇지 않는다. 시각의 단위는 원본 클립의 초다. 실제 관절 측정과 시뮬레이션은 구별하며 TCP는 모델 추정이다.

GX10은 선별된 관절·시각·각도 또는 개방량과 측정/시뮬레이션 구분을 Meta에 전달한다. Ember의 구조화된 응답에는 문장과 이벤트 ID가 있다. GX10은 관절 명칭과 수치 등을 검사하고 Quest는 해당 원본과 구간 안에서 ID를 대조한다. 키는 GX10에서 읽는다. 원본 영상은 전송하지 않는다. [Meta 구조화 출력](https://dev.meta.ai/docs/structured-output) · [Muse Ember](https://dev.meta.ai/docs/muse-ember)

저장 즉시 기기 내 설명이 표시된다. Meta 응답은 비동기로 해당 카드에 저장된다. 카드별 파일에는 원본 ID, 구간, 이벤트 시각·관절·수치, 프로필, 교정 ID, 분석 버전, 모델 이름과 영어 문장이 들어간다. 사용자가 다른 카드를 보는 동안 도착한 응답은 원래 카드에 저장된다. 저장한 문장은 이후 오프라인에서도 연다. 유효한 자세가 없는 구간에는 이동 버튼을 만들지 않는다.

## GX10과 Quest 연결

GX10의 `tools/motion_notes` 파일을 `~/workspace/ghostlab-so101/motion-notes/`에 두고 사용자 계정으로 다음 명령을 실행한다. 사용자의 기존 환경 파일에서 지정한 변수만 읽으며 해당 파일의 셸 명령을 실행하지 않는다.

```sh
cd ~/workspace/ghostlab-so101/motion-notes
python3 setup_gateway.py install --host 192.168.50.27 --key-file ~/edgegate/.env --key-name META_API_KEY
systemctl --user status ghostlab-motion-notes.service
```

PC에서 설치된 헤드셋을 USB로 연결하고 다음 명령을 실행한다. `adb`가 PATH에 없으면 `--adb`로 경로를 지정한다. Quest에는 로컬 서버의 인증서 지문과 해당 기기 토큰만 전달된다. 페어링 설정은 회사 설치 ZIP에 포함되지 않는다.

```sh
python tools/motion_notes/pair_quest.py --wsl --ssh gx10 --host 192.168.50.27 --serial HEADSET_SERIAL
```

호스트는 사설 주소의 TCP 48712와 사용자 systemd 서비스를 사용한다. 중지와 자동 시작 해제는 `systemctl --user disable --now ghostlab-motion-notes.service`로 한다. 서비스 로그에는 모델, 토큰 수, 캐시 여부와 상태 코드가 남는다.

## 외부 평가용 HTTPS 배포 준비

현재 배포 설정의 공개 주소는 비어 있다. **Try motion notes**에서 동봉한 실제 Meta 설명을 보려면 인터넷이나 키가 필요 없다. 외부 평가자가 동봉 기록의 새 구간으로 실시간 생성을 시험하게 하려면 다음 절차를 사용한다.

1. 프로젝트 루트에서 `docker build -f tools/motion_notes/Dockerfile -t ghostlab-judge-notes .`로 이미지를 만든다. 서버는 허용된 실제 기록 한 개와 원본 구간의 시작·끝만 받으며 관절 근거는 서버가 직접 다시 계산한다.
2. HTTPS를 종료하는 관리형 호스트에 컨테이너 한 복제본과 영구 볼륨 `/data`를 구성한다. 비밀 저장소에서 `MODEL_API_KEY`를 주입한다. `GHOSTLAB_TOTAL_CALLS`와 `GHOSTLAB_DAILY_CALLS`는 운영자가 허용하는 양수로 설정한다. 예를 들어 100/20은 전체 100회·UTC 하루 20회의 공급자 호출 한도다. 실패·검증 재시도도 호출 전에 차감하며 캐시 적중은 차감하지 않는다. 볼륨에는 캐시와 한도 사용량이 함께 남아야 한다.
3. 서비스의 내부 포트는 8080, 상태 확인은 `GET /healthz`다. TLS가 적용된 심사용 도메인의 `POST /v1/judge-notes`만 허용한다. 사설 GX10의 관절·영상 서비스는 공개 배포에 포함되지 않는다.
4. `Assets/GhostLab/Resources/SO101/judge-gateway.json`의 `endpoint`에 `https://심사용도메인/v1/judge-notes`를 설정하고 APK를 다시 빌드한다. 일반 헤드셋에서는 플랫폼의 서버 인증서 검사를 사용한다. Meta 키나 별도 평가자 로그인은 APK에 필요 없다.
5. 제출 전에 외부 네트워크의 새 Quest에서 동봉 예시와 다른 구간을 저장하고, 생성된 문장의 양쪽 시간을 눌러 결과를 확인한다. 한도 초과나 오프라인에서도 기기 내 설명과 재생을 사용할 수 있다. 제출 후 평가 기간에는 지정된 주소와 앱 버전을 유지한다. [평가자 첫 실행](JUDGE_FIRST_RUN.md)
