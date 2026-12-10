using MyLittleRPG_Etape5.Models;
using MyLittleRPG_Etape5.Models.DTO;

namespace MyLittleRPG_Etape5.Helpers
{
    public static class CombatHelper
    {
        /// <summary>
        /// •	Facteur aléatoire : nombre aléatoire entre 0,8 et 1,25. permet de calculer facteur attaque semi randomizéd
        /// </summary>
        private static double RandF()
            => 0.8 + Random.Shared.NextDouble() * (1.25 - 0.8);

        /// <param name="force">de la personne attaquante</param>
        /// <param name="defense">de la personne attaqué</param>
        /// <param name="facteur">•	Facteur aléatoire : nombre aléatoire entre 0,8 et 1,25.</param>
        /// <returns>Int nb dmg à appliquer.Si le calcul de dégâts donne un résultat négatif ou nul, aucun dégât n'est infligé.  </returns>
        public static int CalcDmg(int force, int defense, double facteur)
            => Math.Max(0, (int)((force - defense) * facteur));

        /// <summary>
        /// Calculer et appliquer les dmg d'attaque des deux côtés simulatnéement
        /// </summary>
        /// <param name="player">instance joueur</param>
        /// <param name="thisM">THIS monstre rencontré</param>
        public static FightResultDTO Fight(Personnage player, InstanceMonstre thisM)
        {
            double thisRandom = RandF();

            //Les dégâts sont calculés et appliqués simultanément aux deux combattants
            int monsterDmg = CalcDmg(player.Force, thisM.Defense, thisRandom);
            int playerDmg = CalcDmg(thisM.Force, player.Defense, thisRandom);

            thisM.CurrentHP -= monsterDmg;
            player.PointsVie -= playerDmg;

            //Math.max to avoid negative HP left is player overkills a monster
            return new FightResultDTO { MonsterDmg = monsterDmg, MonsterHpLeft = Math.Max(0, thisM.CurrentHP), MonsterName = thisM.Monstre!.Nom, PlayerDmg = playerDmg };
        }

        /// <summary>
        /// Calculate, gain xp and assign it to the player that won. changes directly the obj
        /// </summary>
        /// <param name="winner">Player that won the fight to change their stats</param>
        /// <param name="mBeaten">Data of THIS monster</param>
        /// <returns>qty of xp gained for player</returns>
        public static int CalcAndGainXP(Personnage winner, InstanceMonstre mBeaten)
        {
            //Expérience gagnée = BaseXPMonstre + NiveauMonstre × 10
            int xpGain = mBeaten.Monstre!.ExperienceBase + mBeaten.Niveau * 10;

            winner.Experience += xpGain;

            // nv 2 = 100xp  et nv 3 = 200xp. si xp <= 105 niv 2 pas 3
            while (winner.Niveau * 100 <= winner.Experience)
            {
                //•	Toutes les statistiques du joueur (Force, Défense, HP Max) augmentent de 1
                //•	Les HP actuels du joueur sont restaurés au maximum

                //stops while loop once niveau increases until nv*100 is higher than xp
                winner.Niveau++;
                winner.Force++;
                winner.Defense++;
                winner.PointsVieMax++;
                winner.PointsVie = winner.PointsVieMax;
            }

            return xpGain;
        }
    }
}