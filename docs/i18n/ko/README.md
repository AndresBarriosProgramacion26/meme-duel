# Meme Duel

<!-- languages -->
[Tiếng Việt](../../../README.md) · [English](../../../README.en.md) · [日本語](../ja/README.md) · **한국어** · [简体中文](../zh-Hans/README.md) · [繁體中文](../zh-Hant/README.md) · [Español (Latinoamérica)](../es-419/README.md) · [Português (Brasil)](../pt-BR/README.md) · [Français](../fr/README.md) · [Deutsch](../de/README.md) · [Italiano](../it/README.md)
<!-- /languages -->

[Windows 64비트 버전 다운로드](https://github.com/JameSteven404/meme-duel/releases/latest) · [웹 프로토타입 체험](https://jamesteven404.github.io/meme-duel/home.html) · [기여 안내](CONTRIBUTING.md) · [규칙 안내서(베트남어)](../../../docs/rust/LUAT.md) · [개발 로드맵](../../../docs/rust/LO-TRINH.md) · [테스트 방법](../../../docs/rust/QA.md) · [프로젝트 구조](../../../docs/BAN-DO.md)

Mèo “Hả?”를 소환해 Mèo Xoay Vòng Vòng을 필드에 불러 보세요. 두 몬스터를 소재로 Hoàng Thượng을 소환하면 다른 고양이들의 공격력이 올라갑니다. Meme Duel은 세계 각지의 인터넷 밈을 소재로 커뮤니티가 함께 만드는 카드 게임입니다.

## 게임 시작하기

Windows용 ZIP 파일의 압축을 모두 푼 뒤 해당 폴더에서 **MemeDuel.exe** 를 실행하세요. 메인 메뉴 상단의 **VI · Tiếng Việt** 를 누르고 **한국어** 를 선택하면 다음에 실행할 때도 한국어로 표시됩니다.

**처음 플레이하시나요?** Windows 버전의 메인 메뉴에서 **플레이 방법** 을 선택하세요. **기초**, **연계**, **응용** 세 과정에 걸쳐 [총 15개 강의와 39개 실습 단계](../../../docs/rust/HUONG-DAN-CHOI.md)를 따라 해 보세요. 잘못 선택해도 바로 다시 시도할 수 있습니다. `H` 키로 힌트를 켜거나 끄고 `Esc` 키로 강의 목록에 돌아가세요. 게임이 현재 단계를 기억하므로 이어서 연습할 수 있습니다.

`main` 브랜치에는 **플레이할 수 있는 카드 929장**과 기본 덱 35종, [포함된 이미지를 모두 대조한 추가 덱 4종](../../../docs/rust/BON-BO.md)이 있습니다. AI 난이도는 3단계이며 스토리는 총 8화입니다. 카드 목록에는 이미지를 기다리는 카드까지 포함해 각 카드를 규칙에 맞게 쓰는 예시 리플레이가 하나씩 있습니다. 밈 자료집에는 사용이 일시 중단된 카드 코드 4개도 보존되어 있어 총 933개 항목을 조회할 수 있습니다.

Windows판에서 **Kho bài → Phóng to → Xem trên sân**(카드 목록 → 확대 → 필드에서 보기)을 선택하면 리플레이를 볼 수 있습니다. **Kho bài → Gốc meme**(카드 목록 → 밈의 출처)에서 원래 밈 이름으로 검색하면 어떤 근거로 해당 밈을 식별했는지 확인할 수 있습니다. 덱의 첫 수를 연습하려면 **Đấu tự do → Học cách đánh**(자유 대전 → 플레이 방법 배우기)를, 스토리 모드를 즐기려면 **Chơi cốt truyện**(스토리 플레이)을 선택하세요. `H` 키를 누르면 힌트가 나오고 `Enter` 키를 누르면 추천한 수를 실행합니다.

**Xem triệu hồi**(소환 연출 보기)에서는 실제 대전에서 나온 장면 19개를 볼 수 있습니다. 소환 연출에는 실제 카드 앞면이나 일러스트를 2D로 사용합니다.

[동료](../../../docs/rust/LINH-THU.md) 메뉴에서 3D 동료 8종 중 하나를 고를 수 있습니다. **기본 동료** 탭에 4종, **필드 세트** 탭에 테마별로 한 종씩 총 4종이 있습니다. **세트 적용**으로 동료와 필드를 함께 선택하거나 원하는 대로 조합하세요. 3D 대전 보드 양쪽에는 각 플레이어가 고른 필드 테마에 따라 받침대 4종 중 하나가 나타납니다.

내 PC에서 AI와 대전하거나 사설 네트워크에서 [Đấu với bạn](../../../docs/rust/LAN.md)(친구와 대전)을 이용해 보세요. PC 한 대에서 Windows 클라이언트 두 개를 연결한 경우와 WSL의 Linux 호스트에 Windows 클라이언트를 연결한 경우를 테스트했습니다. 서로 다른 실제 PC 두 대에서의 대전은 아직 확인하지 못했습니다.

[TypeScript 프로토타입](../../../design/)은 `npm ci` 후 `npx vite design`을 실행해 따로 시작할 수 있습니다. 규칙과 저장 데이터, 네트워크 기능도 Windows판과 별개입니다.

Windows 실행 파일과 같은 폴더에 있는 **Doi-chieu-meme.html**을 열면 카드와 [밈 출처 자료](../../../arena/data/meme-review.json)를 대조할 수 있습니다. 이 페이지에서는 밈을 정확히 식별했는지와 이미지가 해당 밈에 얼마나 잘 맞는지를 따로 기록합니다. Windows판의 **Xem triệu hồi → Clip X1 của bạn**(소환 연출 보기 → 내 X1 영상)에서는 [내 PC의 X1용 MP4를 미리 보고 연출 시점을 지정](../../../docs/rust/CLIP-X1.md)할 수 있습니다. 이 설정은 게임을 종료할 때까지 유지됩니다. 번호에 맞춰 교체할 이미지를 고르거나 ZIP 파일 하나로 묶으려면 **Gom-anh.html**을 여세요. 두 페이지 모두 파일을 서버로 전송하지 않습니다.

`node scripts/arena/balance-book.mjs` 명령을 실행하고 `arena/out/guide/Can-bang.html` 파일을 열면 [35개 덱의 비교 결과](../../../docs/rust/DOI-CHIEU-BOT.md)를 볼 수 있습니다. 상대 덱별로 결과를 걸러 보거나, AI 난이도별 차이를 비교하거나, 카드를 한 장 바꿨을 때 여섯 조각을 모아 승리하는 비율이 어떻게 달라지는지 확인하세요. 오프라인 뷰어와 해설은 베트남어로 제공됩니다.

### 원본 여섯 조각 찾기

**Kẻ Nhảy Múa** 또는 **Vũ Công Người Brazil**로 검색하면 X1–X6이 현재 카드명으로 표시됩니다. **Ricardo Milos**로 검색하면 장착 카드 US18도 나옵니다. 승리 조건에 포함되는 것은 자신의 패와 자기 필드에 앞면으로 놓인 카드 중 코드가 서로 다른 X1–X6뿐입니다. **Xem triệu hồi → Xem Phá Phong Ấn**(소환 연출 보기 → 봉인 해제 보기)에서 원본 카드 여섯 장이 모두 등장하는 승리 장면을 다시 볼 수 있습니다.

**Đã khớp**(일치 확인) 필터를 적용하면 사용 가능한 카드 중 밈의 정체와 이미지 일치를 모두 확인한 649장이 표시됩니다. 이 밖에 133장은 알맞은 이미지가 필요합니다. 원본 파일과 출처 메모를 ZIP 하나로 묶는 방법은 [번호별 이미지 제출 안내](../../../docs/rust/NHAN-ANH.md)를 참고하세요.

## 카드 제안하기

[Meme Duel Studio](../../../studio/README.en.md)는 독립적으로 실행되는 오프라인 편집기입니다. 초안과 원본을 비교하고 Rust에서 같은 조건으로 두 버전의 AI 대전을 진행한 뒤 개발팀이 검토할 제안서를 내보낼 수 있습니다. 공개 버전은 사용자가 직접 파일을 선택할 수 있도록 이미지 칸이 비어 있습니다. 실제 밈임을 확인할 수 있는 자료와 커뮤니티에서 재사용한 사례를 첨부해 주세요.

## 규칙 검증하기

다음 검사는 안정 버전의 Rust와 Cargo만 있으면 실행할 수 있습니다.

```sh
cargo test --locked -p meme-duel-core
cargo run --locked --release -p meme-duel-core --example album_lines -- --check
```

## Windows판 빌드하기

Windows x64, PowerShell, Rust, Node.js 24 이상, Unity Editor **6000.3.30f1** 및 해당 버전의 Windows 빌드 지원 모듈이 필요합니다. 일괄 빌드 전에 Unity Editor에서 이 프로젝트를 닫으세요. 저장소 루트에서 다음 명령을 실행합니다.

```powershell
npm ci
npx playwright install chromium
.\scripts\arena\build.ps1
.\arena\out\Windows\MemeDuel.exe
```

Unity를 기본 경로 외의 위치에 설치했다면 `-Unity 'path-to-Unity.exe'` 옵션을 지정하세요. `-StageOnly` 옵션을 사용하면 에디터를 시작하지 않고 네이티브 라이브러리, 카드 인쇄용 이미지와 에셋을 준비할 수 있습니다.

테스트 빌드를 배포하려면 `.\scripts\arena\build.ps1 -ReleaseZip` 명령을 실행하세요. 새로 준비한 폴더의 내용을 검사한 뒤 `arena/out/Meme-Duel-Windows.zip` 파일을 만듭니다. 사용할 PC마다 ZIP 전체를 풀고 LAN 대전을 시작하기 전에 **BẢN**(버전) 코드가 일치하는지 확인하세요. 오프라인 안내서는 `Choi-ngay.html` 파일에 있습니다.

## 소스 코드와 자료 찾기

| 분야 | 먼저 볼 곳 |
|---|---|
| 가능한 행동, 효과, 비공개 정보, AI | [Rust 코어](../../../arena/core/src/) · [효과](../../../arena/core/src/skills.rs) · [플레이어별 공개 범위](../../../arena/core/src/view.rs) · [AI](../../../docs/rust/BOT.md) |
| 카드 데이터, 덱 설계, 밸런스 | [카드별 설정](../../../arena/data/rules.tsv) · [덱](../../../arena/data/presets.json) · [전략](../../../arena/data/strategy.tsv) · [비교 기준](../../../docs/rust/CAN-BANG.md) |
| 게임 클라이언트 | [Unity](../../../unity/MemeDuel/Assets/Scripts/) · [Blender](../../../arena/blender/) · [시각 디자인](../../../arena/brand/) |
| 성능과 LAN | [측정 결과](../../../docs/rust/HIEU-NANG-KHO.md) · [도구](../../../docs/rust/REFRAME-TOI-UU.md) · [LAN](../../../docs/rust/LAN.md) · [인터넷 대전방](../../../docs/rust/CHOI-VOI-BAN.md) |
| 에셋 | [이미지 검사](../../../scripts/images/README.md) · [카드 인쇄 레이아웃](../../../arena/print/) · [크레딧](../../../docs/rust/credit/Ghi-cong.md) |

## 커뮤니티

[아이디어나 버그를 알려 주세요](https://github.com/JameSteven404/meme-duel/issues/new/choose). 커뮤니티 구성원은 카드와 효과를 제안할 수 있습니다. 프로젝트 관리자가 카드 간 상호작용을 테스트하고 실제 대전에 적용할 수치를 결정합니다. 자세한 방법은 [기여 안내](CONTRIBUTING.md)를 참고하세요. 공개 보고서에는 개인 저장 파일, 개인을 식별할 수 있는 정보, 대전방 코드를 넣지 마세요. 크레딧 정정이나 이미지 삭제를 요청할 때는 카드 코드와 출처를 함께 보내 주세요.

프로젝트의 코드와 글은 [GNU AGPL v3](../../../LICENSE)에 따라 배포합니다. 글꼴과 이미지에는 별도의 크레딧과 이용 조건이 있습니다. Meme Duel은 커뮤니티가 독립적으로 진행하는 프로젝트이며, 코나미 및 유희왕과 제휴 관계가 없습니다.
