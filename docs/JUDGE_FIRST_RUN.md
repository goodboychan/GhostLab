# 심사자가 처음 실행할 때

GhostLab의 Productivity 사용자는 텔레오퍼레이션을 마친 뒤 로봇이 방향을 바꾼 순간을 찾아 동료에게 남기려는 사람이다. 심사자에게는 실제 SO-101 기록을 APK에 담아 제공한다. 첫 체험은 앉은 자리에서 손 하나로 진행한다.

## 심사자에게 건넬 영어 안내

> Pinch **Try motion notes**. Pick a timestamp to see the original pose and the highlighted joint. Choose **Replay moment** to watch just before and after it. In **Saved reviews**, choose a tag and **Save range** to keep your own review.

동봉 예시는 원본 3–17초 구간이다. **4.21s**를 집으면 집게가 59.6% 열렸다가 방향을 바꾸는 시점으로, **12.61s**를 집으면 손목 굽힘이 −74.4°에 도달한 시점으로 이동한다. 시각을 누르면 재생이 멈추고 해당 부품을 잠시 강조한다. **Replay moment**는 저장 구간 안에서 해당 시점 전 0.8초와 후 1.2초까지를 0.25배속으로 보여 준다.

**Meta · Offline example**은 실제 Meta Model API 결과를 앱에 동봉했다는 표시다. **Meta**는 이미 생성한 응답도 포함한다. **On device**는 측정값으로 기기에서 만든 설명이다. 새로운 구간도 저장·탐색할 수 있고, 페어링된 GX10이 연결되면 새 영어 설명을 요청한다. 공개 심사 서버 주소는 이번 패키지에서 비워 둔다.

## 오피스아워에서 적용한 내용

공개된 세션 소개와 Meta의 손 입력 가이드를 확인했다. 회원 전용 녹취나 발표자의 발언을 인용한 내용은 아니다.

| 공개 세션 | GhostLab에 적용할 점 |
| --- | --- |
| 10월 8일 손 입력 튜토리얼, 10월 28일 시각적 온보딩 | 설명은 두 줄까지만 표시하고 누를 수 있는 시각을 강조한다. 핀치 직후 흰 타임라인과 실제 관절이 함께 반응하게 한다. [공식 세션 소개](https://start-developer-competition-26.devpost.com/details/webinars-office-hours) · [Meta 손 입력 가이드](https://developers.meta.com/vr/design/hands-onboarding-best-practices/) |
| 11월 5일 외부 사용자 모집, 11월 6일 비게임 앱 플레이테스트 | 회사 Quest 3에서 처음 보는 사람에게 “Find a moment when the robot changes direction and save it” 한 문장만 준다. 시간을 처음 누르기까지 걸린 시간, 맞는 관절을 찾았는지, 저장한 구간을 다시 열었는지 기록한다. [공식 세션 소개](https://start-developer-competition-26.devpost.com/details/webinars-office-hours) |
| 11월 9일 XRCC 영상 워크숍 | 영상 첫 3초에 시각을 집는 손과 바뀐 관절 자세를 함께 보여 준다. 다음 장면에 실제 기록과 저장 과정을 넣고, 1920×1080으로 내보내 글자를 확인한다. [워크숍 영상 링크](https://www.youtube.com/watch?v=Le74vKBFmc4) · [공개 워크숍 설명](https://start-developer-competition-26.devpost.com/details/webinars-office-hours) |
| 11월 10일 VR 버튼 UI | 문장의 시각과 문장 전체를 같은 입력 영역으로 만들고, 작업대에 고정한 두 줄을 손이 닿는 앞쪽에 놓는다. 착용자가 양손 각각으로 시간 버튼을 쉽게 누르는지 확인한다. [공식 세션 소개](https://start-developer-competition-26.devpost.com/details/webinars-office-hours) |

11월 13일(행사 현지 날짜)의 Submission Walkthrough는 이 문서를 작성할 때 예정된 세션이다. 공개 안내에서는 채널 링크를 다른 계정으로 열어 보는 절차와 공개 영상 접근을 다룬다. [공식 일정](https://start-developer-competition-26.devpost.com/details/webinars-office-hours)

공식 심사는 창의성, 경험 설계, 기술 구현, 완성도·발표를 같은 비중으로 평가한다. GhostLab의 시연에서는 한 번의 핀치로 시각·원본 자세·관련 관절을 함께 확인하는 장면을 먼저 보여 주고, 실물 Follower 관찰은 실제 책상과 팔이 보이는 사용 맥락에서 보여 준다. 기술 성능은 해당 빌드와 기기에서 측정한 범위로 표시한다. [공식 심사 기준](https://start-developer-competition-26.devpost.com/details/judging)

## 제출과 현장 시험

Unity 빌드의 제출 경로는 Meta Developer Dashboard의 **Competition** 릴리스 채널과 초대 URL이다. 회사 ZIP은 USB 설치 시험에 사용한다. 제출 영상은 3분 미만으로 공개 YouTube 또는 Vimeo 링크를 제공한다. 손 입력 전 과정, 착석 상태의 조작성, 처음 쓰는 계정의 설치·실행을 실제 기기에서 확인한다. 응모 Division은 2026년 9월 24일 이전의 프로젝트·코드 이력에 따라 결정한다. [대회 규정](https://start-developer-competition-26.devpost.com/rules) · [심사 기준](https://start-developer-competition-26.devpost.com/details/judging)
