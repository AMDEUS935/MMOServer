using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Server.Data;
using System;
using System.Collections.Generic;
using System.Text;
using static Server.DB.DataModel;

namespace Server.DB
{
	// 서버가 DB랑 대화하는 창구 (어떤 테이블이 있는지 / 어디에 연결할지 / 테이블 규칙은 뭔지)
	// DbContext를 상속하면 EF Core가 데이터베이스와 연결
	public class AppDbContext : DbContext 
	{
		// 다루는 테이블 목록 (계정,플레이어)
		public DbSet<AccountDb> Accounts { get; set; }
		public DbSet<PlayerDb> Players { get; set; }
		public DbSet<ItemDb> Items { get; set; }

		// 학습용 로깅 도구 (콘솔로 출력)
		static readonly ILoggerFactory _logger = LoggerFactory.Create(builder => { builder.AddConsole(); });

		string _connectionString = @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=GameDB;Integrated Security=True;Connect Timeout=30;Encrypt=False;Trust Server Certificate=False;Application Intent=ReadWrite;Multi Subnet Failover=False";

		// 연결 설정, 부모(DbContext)가 이미 가진 빈 메서드에 내용을 채워서 사용
		protected override void OnConfiguring(DbContextOptionsBuilder options)
		{
			options // options.UseLoggerFactory(...)랑 options.UseSqlServer(...)을 한꺼번에 
				.UseLoggerFactory(_logger) // _logger 로거를 장착 후 서버에서 사용
				.UseSqlServer(ConfigManager.Config == null ? _connectionString : ConfigManager.Config.connectionString); // SQL Server 사용
		}

		// 테이블 세부 규칙 설정
		protected override void OnModelCreating(ModelBuilder builder)
		{
			// AccountDb 테이블의 / AccountName 칸에 인덱스를 걸고 / 중복은 금지
			builder.Entity<AccountDb>()
				.HasIndex(a => a.AccountName) // 같은 계정 이름이 두 개면 로그인할 때 누군지 구분하기 위해서 사용
				.IsUnique(); // 책 뒤의 색인처럼, 이름으로 빠르게 검색.

			// PlayerDb 테이블의 / PlayerName 칸에 인덱스를 걸고 / 중복은 금지
			builder.Entity<PlayerDb>()
				.HasIndex(p => p.PlayerName)
				.IsUnique();

		}
	}
}
