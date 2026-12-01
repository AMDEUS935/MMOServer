using Google.Protobuf.Protocol;
using Server.DB;
using Server.Game.Item;
using Server.Game.Object;
using Server.Game.Room;

namespace Server.Game
{
	public class Player : GameObject
	{
		public int PlayerDbId { get; set; }
		public ClientSession Session { get; set; }
		public Inventory Inven { get; private set; } = new Inventory();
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
