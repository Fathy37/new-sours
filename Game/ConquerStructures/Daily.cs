using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using MessiProject.Network.GamePackets;
namespace MessiProject.Game.ConquerStructures
{
    public class Daily
    {
        public static bool DailyPks = false;
        public static ushort Map = 8877;
        public static bool signup = false;
        public static int howmanyinmap = 0;
        public static int howmanyinmap2 = 0;
        public static int howmanyinmap3 = 0;
        public static int TopDlClaim = 0;
        public static int TopGlClaim = 0;
        public static void AddDl()
        {
            TopDlClaim++;
            //return;
        }
        public static void AddGl()
        {
            TopGlClaim++;
            //return;
        }
        public static void CheackAlive()
        {
            howmanyinmap = 0;
            foreach (Client.GameClient client in Program.GamePool)
            {
                if (client.Entity.MapID == 8877 && client.Entity.Hitpoints >= 1)
                {
                    howmanyinmap += 1;
                    MessiProject.Kernel.SendWorldMessage(new MessiProject.Network.GamePackets.Message("Players Alive in DailyPk Now: " + howmanyinmap + " ", System.Drawing.Color.Black, MessiProject.Network.GamePackets.Message.FirstRightCorner), Program.GamePool);
                }

            }
        }
        public static void CheackAlive3()
        {
            howmanyinmap2 = 0;
            foreach (Client.GameClient client in Program.GamePool)
            {
                if (client.Entity.MapID == 3333 && client.Entity.Hitpoints >= 1)
                {
                    howmanyinmap2 += 1;
                    MessiProject.Kernel.SendWorldMessage(new MessiProject.Network.GamePackets.Message("Players Alive in LastManStanding: " + howmanyinmap2 + " ", System.Drawing.Color.Black, MessiProject.Network.GamePackets.Message.FirstRightCorner), Program.GamePool);
                }

            }
        }
        public static void CheackAlive2()
        {
            howmanyinmap2 = 0;
            foreach (Client.GameClient client in Program.GamePool)
            {
                if (client.Entity.MapID == 5540 && client.Entity.Hitpoints >= 1)
                {
                    howmanyinmap2 += 1;
                    MessiProject.Kernel.SendWorldMessage(new MessiProject.Network.GamePackets.Message("Players Alive in TheHellPK: " + howmanyinmap2 + " ", System.Drawing.Color.Black, MessiProject.Network.GamePackets.Message.FirstRightCorner), Program.GamePool);
                }

            }
        }
        public static void CheackSpouse()
        {
            howmanyinmap3 = 0;
            foreach (Client.GameClient client in Program.GamePool)
            {
                if (client.Entity.MapID == 1090 && client.Entity.Hitpoints >= 1)
                {
                    if (client.Entity.Body == 1003 || client.Entity.Body == 1004)
                    {
                        howmanyinmap3 += 1;
                        MessiProject.Kernel.SendWorldMessage(new MessiProject.Network.GamePackets.Message("Teams Alive in CouplesPk: " + howmanyinmap3 + " ", System.Drawing.Color.Black, MessiProject.Network.GamePackets.Message.FirstRightCorner), Program.GamePool);

                    }
                }
            }
        }
        public static void SignUp()
        {
            foreach (Client.GameClient client in Program.GamePool)
                if (DateTime.Now.Minute == 00 && signup == false && client.Entity.Class >= 10 && client.Entity.Class <= 15)
                {
                    signup = true;
                    DailyPks = true;
                    client.Entity.Status = 0;
                    client.Entity.RemoveFlag(MessiProject.Network.GamePackets.Update.Flags.TopTrojan);
                }
        }


        public static void End()
        {
            if (DateTime.Now.Minute == 30)
            {
                //signup = false;
                //DailyPks = false;
                foreach (Client.GameClient client in Program.GamePool)
                {
                    if (DateTime.Now.Minute == 30)
                    {
                        client.Entity.ConquerPoints += 150;
                        MessiProject.Kernel.SendWorldMessage(new MessiProject.Network.GamePackets.Message("[PhoenixCo]: Daily Has Ended Come Next Hour ", System.Drawing.Color.Red, MessiProject.Network.GamePackets.Message.TopLeft), Program.GamePool);
                    }
                    if (client.Entity.MapID == 8877)
                    {
                        client.Entity.Teleport(1002, 400, 400);
                    }
                    client.Entity.RemoveFlag(Update.Flags.Flashy);
                }
            }
        }
    }
}
