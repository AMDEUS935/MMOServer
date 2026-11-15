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
		// Player 테이블과 연결되는 클래스
		public class PlayerDb
		{
			// EF Core가 기본 키(Primary Key)로 인식
			public int PlayerDbId { get; set; }

			// 플레이어 이름을 저장
			public string PlayerName { get; set; }

			// 이 플레이어가 어떤 계정에 속해 있는지 나타냄
			// 여러 Player가 하나의 Account에 연결
			[ForeignKey("Account")]
			public int AccountDbId { get; set; }
			public AccountDb Account { get; set; }

			public int Level { get; set; }
			public int Hp { get; set; }
			public int MaxHp { get; set; }
			public int Attack { get; set; }
			public float Speed { get; set; }
			public int TotalExp { get; set; }
		}
	}
}
