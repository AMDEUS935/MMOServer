using Server.Data;
using Server.DB;
using Server.Game;
using Server.Game.Room;
using ServerCore;
using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace Server
{
    class Program
	{
		static Listener _listener = new Listener();

		static void GameLogicThread(GameRoom room)
		{
			while (true)
			{
				room.Update();
				Thread.Sleep(10);
			}
		}

		static void Main(string[] args)
		{
			ConfigManager.LoadConfig();
			DataManager.LoadData();

			GameRoom room = RoomManager.Instance.Add(1);

			string host = Dns.GetHostName();
			IPHostEntry ipHost = Dns.GetHostEntry(host);
			IPAddress ipAddr = ipHost.AddressList[0];
			IPEndPoint endPoint = new IPEndPoint(ipAddr, 7777);

			_listener.Init(endPoint, () => { return SessionManager.Instance.Generate(); });
			Console.WriteLine("Listening...");

			Thread gameThread = new Thread(() => { GameLogicThread(room); });
			gameThread.Start();

			while (true)
			{
				DbTransaction.Instance.Flush();
			}
		}
	}
}


