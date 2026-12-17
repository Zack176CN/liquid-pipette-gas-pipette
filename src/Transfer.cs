using System;
using System.Globalization;
using System.Runtime.InteropServices;

namespace PrecisionPipette
{
    public enum Phase { Empty, Gas, Liquid, Blocked }

    public static class Dose
    {
        public static readonly string[] Symbols = { "μg", "mg", "g", "kg" };
        public static readonly long[] Scale = { 1L, 1000L, 1000000L, 1000000000L };
        public static long Min(Phase phase) => phase == Phase.Gas ? 1L : 1000000L;
        public static long Max(Phase phase) => phase == Phase.Gas ? 5000000000L : 10000000000L;

        public static bool TryRead(string text, int unit, Phase phase, out long micrograms)
        {
            micrograms = 0;
            if (unit < 0 || unit >= Scale.Length || string.IsNullOrWhiteSpace(text)) return false;
            if (!decimal.TryParse(text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out decimal value) || value > Max(phase)) return false;
            value *= Scale[unit];
            if (value < Min(phase) || value > Max(phase) || value != decimal.Truncate(value)) return false;
            micrograms = (long)value;
            return true;
        }

        public static string Number(long ug, int unit) =>
            ((decimal)ug / Scale[unit]).ToString("0.#########", CultureInfo.InvariantCulture);

        public static string Format(long ug)
        {
            int unit = 3;
            while (unit > 0 && ug < Scale[unit]) unit--;
            return Number(ug, unit) + " " + Symbols[unit];
        }
    }

    public struct Sample
    {
        public Phase Phase;
        public int Id;
        public float Kg;
        public double Remainder;
        public float Kelvin;
        public byte Strain;
        public int Germs;
        public double Total => (double)Kg + Remainder;

        public Sample(Phase phase, int id, float kg, float k, int germs = 0, byte strain = 255, double remainder = 0)
        {
            Phase = phase;
            Id = id;
            Kg = kg;
            Kelvin = k;
            Germs = germs;
            Strain = germs == 0 ? byte.MaxValue : strain;
            Remainder = remainder;
        }

        internal bool Valid => Kg > 0 && Kg <= 10000 && Kelvin > 0 && Kelvin <= 10000 &&
            Remainder >= 0 && Remainder < 0.001 && Germs >= 0 && (Germs == 0 || Strain < 255);
    }

    public struct Transfer
    {
        public Sample From, To;
        public double Moved;

        // 游戏按 float 存千克。把不足一格浮点间距的质量留在原格的余量中。
        [StructLayout(LayoutKind.Explicit)]
        private struct Bits
        {
            [FieldOffset(0)] public int Int;
            [FieldOffset(0)] public float Float;
        }

        private static void Add(ref Sample cell, double change)
        {
            double delta = cell.Remainder + change;
            float kg = (float)((double)cell.Kg + delta);
            double left = ((double)cell.Kg - kg) + delta;
            if (left < 0 && kg > 0)
            {
                var bits = new Bits { Float = kg };
                bits.Int--;
                kg = bits.Float;
                left = ((double)cell.Kg - kg) + delta;
            }
            cell.Kg = kg;
            cell.Remainder = Math.Max(0, left);
        }

        public static string Plan(Sample source, Sample target, long ug, out Transfer plan)
        {
            plan = default;
            if ((source.Phase != Phase.Liquid && source.Phase != Phase.Gas) || !source.Valid)
                return "源格已变化";
            if (ug < Dose.Min(source.Phase) || ug > Dose.Max(source.Phase))
                return "抽取量超出范围";
            if (target.Phase == Phase.Empty)
            {
                if (target.Kg != 0 || target.Germs != 0 || !(target.Remainder >= 0 && target.Remainder < 0.001))
                    return "目标格有残留物";
            }
            else if (target.Phase != source.Phase || target.Id != source.Id || !target.Valid)
                return "只能移入真空或同种物质";
            if (target.Germs > 0 && source.Germs > 0 && target.Strain != source.Strain)
                return "两格病菌种类不同";

            double amount = Math.Min(source.Total, (double)(float)(ug / 1e9));
            if (amount + target.Total > 10000) return "目标格压力过高";
            int count = amount == source.Total ? source.Germs :
                (int)Math.Floor(source.Germs * (amount / source.Total));
            if (target.Germs > int.MaxValue - count) return "病菌数超出上限";

            Sample from = source;
            Sample to = target;
            if (amount == source.Total)
                from = new Sample(Phase.Empty, 0, 0, 0);
            else
            {
                Add(ref from, -amount);
                from.Germs -= count;
                if (from.Germs == 0) from.Strain = 255;
                if (!from.Valid) return "源格质量过小";
            }
            to.Phase = source.Phase;
            to.Id = source.Id;
            to.Kelvin = target.Phase == Phase.Empty ? source.Kelvin :
                (float)((target.Kelvin * target.Total + source.Kelvin * amount) / (target.Total + amount));
            if (count > 0) to.Strain = source.Strain;
            to.Germs += count;
            Add(ref to, amount);
            if (!to.Valid) return "无法安全写入目标格";
            plan = new Transfer { From = from, To = to, Moved = amount };
            return null;
        }
    }
}
