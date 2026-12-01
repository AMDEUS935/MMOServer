# MMO Server

C#과 .NET으로 만든 실시간 MMO 게임 서버입니다.

TCP 네트워크, DB 연동을 다루며, 더미 클라이언트로 부하를 발생시켜 **Zone 적용 전후의 서버 CPU 사용률을 직접 측정**했습니다.

---
## 측정 결과

| 항목 | 전 | 후 |
|:---|:---:|:---:|
| **서버 CPU** (더미 100명 / 몬스터 100마리, Zone 적용 전후) | 평균 약 2.9% | **평균 약 0.2%** |
| **C_Move 패킷 크기** (JSON / Protobuf) | 80 bytes | **10 bytes** |

서버 CPU는 DB 연동 이전 버전에서 측정했으며, 자세한 조건은 [부하 테스트 결과](#부하-테스트-결과)에 있습니다.

---

## 작업 범위

- **직접 수행**: Zone 적용 전후 CPU 사용률 비교 측정 (더미 100명 / 몬스터 100마리)
- **직접 + AI(Claude) 활용**: 더미 500명 / 몬스터 500마리 동작 확인, JSON / Protobuf 패킷 크기 비교, README 작성  
- **AI(Claude) 활용**: 비교 측정을 위한 `UseZone` 플래그와 Zone 미적용 분기 로직  
- **강의 기반**: 네트워크 엔진, 게임 로직, DB 연동 구조 (인프런 Rookiss 님의 게임 서버 강의)
---

## 실행 화면

몬스터 100마리와 더미클라이언트 100명이 리스폰되는 상황에서, 

유니티 클라이언트 1명이 Zone 시스템이 적용된 환경에서 적을 처치하는 장면을 담은 플레이 화면입니다.  

(DB 연동 이전 버전, Unity 2019.4에서 촬영)



![Build](docs/Build.gif)

---

## 프로젝트 구조

```
MMOServer/
├── Server/
│   ├── ServerCore/        # 재사용 가능한 네트워크 엔진
│   ├── Server/            # MMO 게임 로직
│   ├── DummyClient/       # 부하 테스트용 더미 클라이언트
│   └── PacketGenerator/   # .proto → C# 패킷 코드 자동 생성기
├── Client/                # Unity 클라이언트
└── Common/
    └── MapData/           # 맵 벽/이동 가능 영역 데이터
```

---

## 핵심 구조

핵심적인 구조는 ServerCore, Server, Client(유니티)로 구성되어 있습니다.
ServerCore는 어떤 게임에도 붙일 수 있게 게임 로직을 넣지 않았고, 그 위에 실제 MMO 로직을 올리는 구조입니다.

### 1. Server Core (네트워크 엔진)
TCP 통신에서 반복적으로 처리해야 하는 것들을 모아두었습니다.

* **Listener**  

  연결 요청을 비동기로 받고, Accept용 SocketAsyncEventArgs를 미리 10개 만들어 재사용합니다.

  연결 요청마다 Accept용 객체를 새로 만들지 않기 위해 이 방식을 선택했습니다

* **Session.cs (Session & PacketSession)** 

  TCP는 데이터가 쪼개져서 오거나 여러 패킷이 붙어서 올 수 있는데, 패킷이 다 모였을 때만 게임 로직으로 넘깁니다.

* **RecvBuffer.cs**  

  수신할 때마다 버퍼를 새로 할당하지 않고 세션마다 미리 잡아둔 공간을 재사용합니다

---

### 2. Server (게임 로직)
여러 유저가 동시에 같은 공간에 있으면 필연적으로 **같은 데이터를 동시에 건드리는 문제**가 생깁니다. 

이걸 어떻게 처리하느냐가 핵심이었습니다.

* **JobSerializer.cs & JobTimer.cs**
  
    * 여러 스레드가 게임 상태를 동시에 변경하면 race condition이 발생하기 때문에, 
    
      작업을 Queue에 쌓고 하나씩 순서대로 꺼내서 처리하였습니다.
    
    * 큐에 넣고 빼는 구간은 lock으로 보호하고, 룸의 작업은 전용 게임 로직 스레드 하나에서만 꺼내 실행합니다
    
* **Zone 시스템**
  
    * 맵을 격자로 나눠서, 패킷이 발생한 위치 기준으로 시야 안에 있는 유저에게만 전송합니다
    
    * 이게 없으면 몬스터 한 마리가 움직일 때마다 접속 중인 모든 유저에게 패킷을 쏘게 됩니다. 
    
* **Monster.cs (FSM 기반 AI)**
  
    * Idle, Moving(추적), Skill, Dead 상태로 나눠서 몬스터 행동을 관리합니다

    * 몬스터의 공격 판정, 피격, 사망을 서버에서 계산하고 클라이언트는 결과만 받습니다. 
    
      클라이언트에서 데미지 계산을 하면 조작이 가능해지기 때문입니다

---

### 3. Database (EF Core + SQL Server)
계정, 캐릭터, 아이템을 DB에 저장하고, 로그인과 게임 입장 시 불러옵니다.

**테이블 구조**

```mermaid
erDiagram
    Account ||--o{ Player : has
    Player |o--o{ Item : owns

    Account {
        int AccountDbId PK
        string AccountName UK
    }
    Player {
        int PlayerDbId PK
        string PlayerName UK
        int AccountDbId FK
        int Level
        int Hp
        int MaxHp
        int Attack
        float Speed
        int TotalExp
    }
    Item {
        int ItemDbId PK
        int TemplateId
        int Count
        int Slot
        int OwnerDbId FK "nullable"
    }
```

* **유니크 인덱스**

    * 계정 이름과 캐릭터 이름에 유니크 인덱스를 걸어, 이름으로 빠르게 조회하고 중복은 DB에서 막습니다

* **nullable 외래키**

    * 바닥에 떨어진 아이템처럼 소유자가 없는 경우를 고려해 `OwnerDbId`를 nullable로 두었습니다

* **게임 로직과 DB 저장 분리**

    * 게임 로직 스레드에서 DB 저장을 기다리면 룸 전체가 멈출 수 있어, 별도 큐에 넣고 다른 스레드에서 처리합니다

    * 저장 후 처리는 다시 룸의 큐에 넣어, 게임 상태를 게임 로직 스레드에서 다루도록 했습니다
---

### 4. Client (유니티 연동)
유니티는 싱글 스레드라 백그라운드에서 패킷을 받아도 유니티 오브젝트를 직접 건드릴 수 없습니다. 

이 제약을 고려해서 구성했습니다.

* **PacketQueue.cs** 

  수신 스레드에서 받은 패킷을 큐에 쌓아두고

* **NetworkManager.cs** 

  매 프레임 메인 스레드에서 꺼내서 처리합니다

---

## 기술 스택

### Server
- Language: C#
- Network: Windows IOCP (TCP)
- Serialization: Protobuf
- Database: SQL Server (LocalDB), Entity Framework Core

### Client
- Engine: Unity
- Language: C#

---

## 부하 테스트 결과

**테스트 환경**: Windows 10 / Intel i5-10600KF @ 4.10GHz / RAM 16GB / Release 빌드

**조건**: 더미 클라이언트 100 / 몬스터 100마리 / 동일 코드에서 UseZone 플래그만 변경

**측정 방법**: 더미 클라이언트 접속 후 Windows 작업 관리자에서 Server 프로세스의 CPU 사용률 확인

> **측정 시점**: DB 연동 이전 버전(Server .NET Core 3.1, DummyClient .NET 8, Unity 2019.4)에서 측정한 결과입니다. DB 연동 이후의 현재 버전은 아직 재측정하지 않았습니다.

| | Zone 적용 전 | Zone 적용 후 |
|:---:|:---:|:---:|
| **서버 CPU** | 약 1.8% ~ 3.9% (평균 약 2.9%) | *약 0.1% ~ 0.3% (평균 약 0.2%)* |

<table>
  <tr>
    <th align="center">Zone 적용 전</th>
    <th align="center">Zone 적용 후</th>
  </tr>
  <tr>
    <td><img src="docs/pre-zone100.png"/></td>
    <td><img src="docs/zone100.PNG"/></td>
  </tr>
</table>

- Zone 적용 전: 몬스터 1마리가 움직일 때마다 접속자 전원에게 패킷을 전송하고, 공격 대상도 전체 플레이어에서 탐색

- Zone 적용 후: 시야 범위 내 플레이어에게만 전송하고, 공격 대상도 주변 Zone에서만 탐색

- 서버 CPU 사용률 **평균 약 2.9% → 약 0.2% (약 93% 감소)**

- 더 큰 규모에서는 Zone 미적용 시 정상 서비스 불가(스폰 지연·응답 마비), Zone 적용 시 정상 동작 

  → Zone 적용 시 더미클라이언트 500명 / 몬스터 500마리까지 동작 확인

---

## 구조를 선택한 이유

**1. 패킷 클래스를 매번 손으로 짜야 할까?  [Protobuf 자동화]**

기존에는 패킷이 추가될 때마다 클래스를 직접 만들고 직렬화 코드도 따로 작성했습니다.

Protobuf 도입 후에는 `.proto` 파일에 구조만 정의하면 패킷 클래스와 핸들러 코드가 자동으로 생성되었습니다.

그리고 패킷 크기도 C_Move 기준으로 JSON 80 bytes에서 Protobuf 10 bytes로 줄었습니다. **(87% 절감)**

![protobuf](docs/protobuf.PNG)

**2. 클라이언트가 데미지를 조작한다면? [서버 권위 구조]**

클라이언트가 피격 정보를 계산해서 보내는 구조는 값을 바꿔치기하면 그냥 통과됩니다.

클라이언트는 스킬을 썼다는 입력만 보내고, 투사체 이동과 타격 판정, 체력 차감을 서버에서 계산합니다.

---

## 개선 과제

* **로그인 보안**
    * 현재는 고유 ID로 계정을 조회하고 없으면 생성하는 방식으로, 비밀번호 등 인증 절차 추가 예정
* **데이터 저장 개선**
    * 현재는 룸을 나갈 때(접속 종료, 사망) HP만 저장하며, 레벨/경험치 등으로 확대 예정
* **아이템 & 인벤토리 시스템**
    * 현재는 DB에 있는 아이템을 불러와 클라이언트에 전달하는 단계까지 구현
    * 몬스터 처치 시 아이템 드롭 및 획득, 장비 착용
* **서버 분리 구조**
    * 현재는 게임 서버 하나로 모든 처리를 담당
    * 게임 서버 / 계정 서버 분리 구조로 전환 예정
---
## 실행 방법

> **개발 환경**: .NET 10 (Server), Unity 6000.6.10f1, SQL Server LocalDB

1. Server 폴더의 솔루션 파일을 Visual Studio로 열기
2. **Server** 프로젝트를 시작 프로젝트로 설정
3. 패키지 관리자 콘솔에서 기본 프로젝트를 **Server**로 선택하고 `Update-Database`를 실행해 DB 생성
4. **Server** 프로젝트 실행
5. Unity Hub에서 `Client/` 폴더를 열고 Play 버튼 클릭
6. (선택) 부하 테스트 시 **DummyClient** 프로젝트 실행
