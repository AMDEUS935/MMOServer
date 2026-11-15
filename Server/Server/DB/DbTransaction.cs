using Microsoft.EntityFrameworkCore;
using Server.Game;
using Server.Game.Object;
using Server.Utills;
using System;
using System.Collections.Generic;
using System.Text;
using static Server.DB.DataModel;

namespace Server.DB
{
	public class DbTransaction : JobSerializer
	{
		public static DbTransaction Instance { get; } = new DbTransaction();

		public static void SavePlayerStatus_AllinOne(Player player, GameRoom room)
		{
			if (player == null || room == null)
				return;

			PlayerDb playerDb = new PlayerDb();
			playerDb.PlayerDbId = player.PlayerDbId;
			playerDb.Hp = player.Stat.Hp;

			Instance.Push(() =>
			{
				using (AppDbContext db = new AppDbContext())
				{
					db.Entry(playerDb).State = EntityState.Unchanged;
					db.Entry(playerDb).Property(nameof(playerDb.Hp)).IsModified = true;
					bool success = db.SaveChangesEx();
					if (success)
					{
						room.Push(() => Console.WriteLine($"Hp Saved({playerDb.Hp})"));
					}
				}
			});
		}

		public static void SavePlayerStatus_Step1(Player player, GameRoom room)
		{
			if (player == null || room == null)
				return;

			PlayerDb playerDb = new PlayerDb();
			playerDb.PlayerDbId = player.PlayerDbId;
			playerDb.Hp = player.Stat.Hp;

			Instance.Push<PlayerDb, GameRoom>(SavePlayerStatus_Step2, playerDb, room);
		}

		public static void SavePlayerStatus_Step2(PlayerDb playerDb, GameRoom room)
		{
			using (AppDbContext db = new AppDbContext())
			{
				db.Entry(playerDb).State = EntityState.Unchanged;
				db.Entry(playerDb).Property(nameof(playerDb.Hp)).IsModified = true;
				
				bool success = db.SaveChangesEx();
				
				if (success)
				{
					room.Push(SavePlayerStatus_Step3, playerDb.Hp);
				}
			}
		}

		public static void SavePlayerStatus_Step3(int hp)
		{
			Console.WriteLine($"Hp Saved({hp})");
		}
	}
}
