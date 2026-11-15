using Google.Protobuf.Protocol;
using Microsoft.EntityFrameworkCore;
using Server.DB;
using Server.Game.Room;
using Server.Utills;
using System;
using System.Collections.Generic;
using System.Text;
using static Server.DB.DataModel;

namespace Server.Game.Object
{
	public class Player : GameObject
	{
		public int PlayerDbId { get; set; }
		public ClientSession Session { get; set; }
		public VisionCube Vision { get; private set; }

		public Player()
		{
			ObjectType = GameObjectType.Player;
			Vision = new VisionCube(this);
		}
		public void OnLeaveGame()
		{
			DbTransaction.SavePlayerStatus_Step1(this, Room);
		}

		public override void OnDamaged(GameObject attacker, int damage)
		{
			base.OnDamaged(attacker, damage);
		}

		public override void OnDead(GameObject attacker)
		{
			base.OnDead(attacker);
		}
	}
}
