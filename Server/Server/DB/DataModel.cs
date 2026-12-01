using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Server.DB
{
	public class DataModel
	{
		// 실제 데이터베이스에서 테이블 이름을 Account로 지정
		// 클래스 이름은 AccountDb이지만 테이블 이름은 Account
		[Table("Account")]
		public class AccountDb
		{
			// EF Core가 기본 키(Primary Key)로 인식
			public int AccountDbId { get; set; }
			public string AccountName { get; set; }

			/* AccountDb 구조
				└── Players
				├── PlayerDb
				├── PlayerDb
				└── PlayerDb */
			// AccountDb 하나가 Players라는 목록을 가지고 있고, 그 목록 안에 PlayerDb 여러 개를 담도록 정의
			// AccountDb와 PlayerDb의 1대다 관계를 표현
			public ICollection<PlayerDb> Players { get; set; }
		}

		[Table("Player")]
		public class PlayerDb // Player 테이블과 연결되는 클래스
		{
			// EF Core가 기본 키(Primary Key)로 인식
			public int PlayerDbId { get; set; }

			// 플레이어 이름을 저장
			public string PlayerName { get; set; }

			// 이 플레이어가 어떤 계정에 속해 있는지 나타냄
			// 여러 Player가 하나의 Account에 연결
			[ForeignKey("Account")]
			public int AccountDbId { get; set; } // Account 테이블의 AccountDbId
			public AccountDb Account { get; set; } // AccountDb 객체를 보유
			public ICollection<ItemDb> Items { get; set; } // 플레어어db에도 아이템 목록을 가지도록 (1대n) = 플레이어 한명 당 아이템 여러 개 보유

			public int Level { get; set; }
			public int Hp { get; set; }
			public int MaxHp { get; set; }
			public int Attack { get; set; }
			public float Speed { get; set; }
			public int TotalExp { get; set; }
		}

		[Table("Item")] // 아이템 테이블
		public class ItemDb // 아이템 테이블 클래스
		{
			public int ItemDbId { get; set; } // 데이터베이스에서 발급하는 ID, 아이템 아이디 구분
			public int TemplateId { get; set; } // 데이터 시트 상에서 어떤 ID인지
			public int Count { get; set; } // 아이템 갯수
			public int Slot { get; set; } // 아이템 슬롯 => 인벤토리 칸 관리를 위해서 필요 / 장비창, 창고창 등에서도 활용가능

			[ForeignKey("Owner")] // 외래키 - Owner랑 연동
			public int? OwnerDbId { get; set; } // PlayerDbId를 외래키로 가져옴.
												// 땅바닥에 버려진 아이템 존재 가능성 -> nullable (?)타입으로 지정
			public PlayerDb Owner { get; set; } // PlayerDb 객체를 보유

			// 인벤토리나 보관함 클래스를 사용하지 않고 Slot을 구분
		}
	}
}
