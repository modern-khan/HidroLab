using System;

namespace HidroLab {
    static class UnitValue {
        public static double Finite(double value){
            if(double.IsNaN(value)||double.IsInfinity(value))throw new ArgumentOutOfRangeException("value");
            return value;
        }
    }
    public struct Celsius {
        public readonly double Value;
        public Celsius(double degrees){Value=UnitValue.Finite(degrees);}
    }
    public struct Hours {
        public readonly double Value;
        public Hours(double hours){Value=UnitValue.Finite(hours);if(hours<0)throw new ArgumentOutOfRangeException("hours");}
    }
    public struct Kilowatt {
        public readonly double Value;
        public Kilowatt(double power){Value=UnitValue.Finite(power);}
        public static Kilowatt FromWatts(double watts){return new Kilowatt(watts/1000);}
        public KilowattHour Over(Hours duration){return new KilowattHour(Value*duration.Value);}
    }
    public struct KilowattHour {
        public readonly double Value;
        public KilowattHour(double energy){Value=UnitValue.Finite(energy);}
        public static KilowattHour operator +(KilowattHour a,KilowattHour b){return new KilowattHour(a.Value+b.Value);}
    }
    public struct PhotonFluxDensity {
        public readonly double MicromolesPerSquareMetreSecond;
        public PhotonFluxDensity(double ppfd){MicromolesPerSquareMetreSecond=UnitValue.Finite(ppfd);if(ppfd<0)throw new ArgumentOutOfRangeException("ppfd");}
        public DailyLightIntegral Over(Hours light){return new DailyLightIntegral(MicromolesPerSquareMetreSecond*light.Value*3600/1000000);}
    }
    public struct DailyLightIntegral {
        public readonly double MolesPerSquareMetre;
        public DailyLightIntegral(double mol){MolesPerSquareMetre=UnitValue.Finite(mol);}
    }
}
