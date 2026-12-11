using System.Linq;

namespace Fener
{
    /// Where each card may be played. Pure rules, no visuals: shared by the player, the bot and the tutorial.
    public static class CardRules
    {
        public static bool IsLight(Tile t) =>
            t.structure == Structure.Lighthouse || t.structure == Structure.RuinLit || t.structure == Structure.Port;

        public static bool InCannonRange(Hex h, Board board) =>
            board.tiles.Values.Any(o => IsLight(o) && Hex.Distance(o.hex, h) <= Captains.CannonRange);

        public static bool IsValid(CardType c, Hex h, Board board, PirateFleet fleet, int portHp, int maxHp)
        {
            var t = board.Get(h);
            if (t == null) return false;
            switch (c)
            {
                case CardType.Lighthouse:
                    return t.revealed && t.ground == Ground.Land && !fleet.Occupied(h) &&
                           (t.structure == Structure.None || t.structure == Structure.Ruin);
                case CardType.Scout:
                    return !t.revealed && board.IsFrontier(h);
                case CardType.Cannon:
                    return fleet.Occupied(h) && InCannonRange(h, board);
                case CardType.Smoke:
                {
                    var p = fleet.At(h);
                    return p != null && t.revealed && p.stunned == 0;
                }
                case CardType.Volley:
                    return IsLight(t) && fleet.ships.Any(s => !s.dead && Hex.Distance(s.hex, h) <= 2);
                case CardType.Buoy:
                    return t.revealed && t.IsWater && t.buoy == 0 && !fleet.Occupied(h);
                case CardType.Wind:
                    return h == board.port && fleet.Alive > 0;
                case CardType.Repair:
                    return h == board.port && portHp < maxHp;
                case CardType.Oil:
                case CardType.Logbook:
                    return true;
            }
            return false;
        }

        public static bool HasAnyTarget(CardType c, Board board, PirateFleet fleet, int portHp, int maxHp) =>
            Cards.Def(c).target == Target.None || board.tiles.Keys.Any(h => IsValid(c, h, board, fleet, portHp, maxHp));

        public static string InvalidReason(CardType c, PirateFleet fleet, int portHp, int maxHp) => c switch
        {
            CardType.Lighthouse => Loc.T("Fener yalnızca sisi açılmış boş bir karaya kurulur.", "Lighthouses go on empty, revealed land."),
            CardType.Scout => Loc.T("Gözcü yalnızca sisin kenarına gidebilir.", "Scouts can only go to the fog's edge."),
            CardType.Wind => fleet.Alive == 0 ? Loc.T("Denizde itilecek korsan yok.", "No pirates to push.") : Loc.T("Rüzgar için limana dokun.", "Tap the port to use Wind."),
            CardType.Repair => portHp >= maxHp ? Loc.T("Liman zaten sağlam.", "The port is already healthy.") : Loc.T("Onarım için limana dokun.", "Tap the port to repair."),
            CardType.Smoke => Loc.T("Görünen bir gemiye dokun.", "Tap a visible ship."),
            CardType.Volley => Loc.T("Yakınında gemi olan bir fenere ya da limana dokun.", "Tap a light or the port with ships nearby."),
            CardType.Buoy => Loc.T("Şamandıra açık ve boş bir deniz karesine konur.", "Buoys go on an empty, revealed sea tile."),
            _ => Loc.T("Top yalnızca fenere ya da limana 2 kare yakın gemiye ulaşır.", "Cannons only reach ships within 2 tiles of a light or the port."),
        };
    }
}
