// Bilimsel regresyon ve doğrulama testleri.
//   HidroLabTests.exe -> tüm kontroller "OK" veya "FAIL" yazar; FAIL varsa çıkış kodu 1.
using System;
using System.IO;
using System.Linq;
using HidroLab;

static class HidroLabTests {
    static int failed;

    static void Check(string name, bool ok, string detail) {
        Console.WriteLine((ok ? "OK    " : "FAIL  ") + name + (ok ? "" : "  -> " + detail));
        if (!ok) failed++;
    }

    static void Between(string name, double value, double low, double high) {
        Check(name, value >= low && value <= high,
              value.ToString("0.000") + " beklenen aralık [" + low + ", " + high + "] dışında");
    }

    static void Main() {
        // 1) Gün uzunluğu (FAO-56 Denklem 24–25 ve 34), Ankara 39,93°K.
        Between("Gün uzunluğu • Mart (≈11,7 sa)",   Ankara.Daylight(2),  11.5, 12.2);
        Between("Gün uzunluğu • Haziran (≈14,8 sa)", Ankara.Daylight(5),  14.6, 15.0);
        Between("Gün uzunluğu • Aralık (≈9,2 sa)",   Ankara.Daylight(11), 9.0,  9.4);

        // 2) Güneş öğlesi: boylam farkı ve denklem zamanıyla her ay için 12:30–13:05 arasında olmalı.
        for (int m = 0; m < 12; m++) {
            double noon = Ankara.SolarNoon(m);
            Between("Güneş öğlesi • " + Ankara.Months[m] + " (" + Ankara.Clock(noon) + ")", noon, 12.5, 13.1);
        }

        // 3) Denklem zamanı bilinen değerlerle uyumlu: Şubat ≈ −14 dk, Kasım ≈ +16 dk.
        Between("Denklem zamanı • Şubat", Ankara.EquationOfTime(1), -15.5, -13.5);
        Between("Denklem zamanı • Kasım", Ankara.EquationOfTime(10), 14, 17);

        // 4) Zarf alanı ve hacim: 8 m × 16 m, saçak 3,2 m, çatı yükselmesi 1,6 m.
        var s = new StudioCase{ModelRevision=7};
        s.House["width"] = 8; s.House["length"] = 16; s.House["eave"] = 3.2; s.House["rise"] = 1.6;
        var layout = LayoutResult.Solve(s);
        double envelope = 2 * 3.2 * (8 + 16) + 8 * 1.6 + 2 * 16 * Math.Sqrt(8 * 8 / 4.0 + 1.6 * 1.6);
        Check("Zarf alanı (kapalı kutu formülü)", Math.Abs(layout.Envelope - envelope) < 0.01,
              layout.Envelope.ToString("0.000") + " ≠ " + envelope.ToString("0.000"));
        Check("Hacim (w·l·(e + r/2))", Math.Abs(layout.Volume - 8 * 16 * (3.2 + 0.8)) < 0.01,
              layout.Volume.ToString("0.000"));

        // 5) Yıllık ortalama, normallerle tutarlı.
        Between("Yıllık ortalama sıcaklık (normaller ≈ 12,6 °C)", Ankara.Mean.Average(), 12.2, 12.9);

        // 6) Oksijen toleransı tutarlılığı (profiles.json = 5 mg/L ile Model.cs uyumu)
        double oxTol = Model.Number(Model.Field("oxygen")[5]);
        Check("Oksijen toleransı profiles.json uyumu (5 mg/L)", Math.Abs(oxTol - 5.0) < 1e-6, "Okunan=" + oxTol);

        // 7) Bitki terleme gizli ısısı fiziksel orantı kontrolü (solar * 0.35 * canopyFrac)
        s.Mushroom = false; s.Month = 7;
        var enJuly = Energy.Run(s, layout);
        double expCanopy = Math.Min(0.85, layout.Surface / Math.Max(1.0, layout.Area));
        double expLatent = enJuly.TranspirationLitersPerDay * PhysicsConstants.LatentHeatKwhPerL;
        Check("Terleme su dengesi -> gizli ısı enerji korunumu", Math.Abs(enJuly.LatentCool - expLatent) < 0.05 && enJuly.TranspirationLitersPerDay > 1.0 && enJuly.IndoorVpdKpa > 0,
              "L=" + enJuly.TranspirationLitersPerDay.ToString("0.0") + ", kWh=" + enJuly.LatentCool.ToString("0.00"));

        // 8) Duyarlılık bandı: belirsizlik > 0 iken anlamlı genişlik, 0 iken sıfır genişlik
        Check("Duyarlılık bandı anlamlı genişlik (U ±%15, ±1,5 °C)",
              enJuly.MonthlyLow < enJuly.MonthlyHigh - 1.0 && enJuly.MonthlyLow <= enJuly.Monthly && enJuly.Monthly <= enJuly.MonthlyHigh,
              enJuly.MonthlyLow.ToString("0.0") + " – " + enJuly.MonthlyHigh.ToString("0.0"));
        s.House["uUncertainty"] = 0; s.House["tempUncertainty"] = 0;
        var enZeroUnc = Energy.Run(s, layout);
        Check("Duyarlılık bandı belirsizlik=0 iken tek değer",
              Math.Abs(enZeroUnc.MonthlyHigh - enZeroUnc.MonthlyLow) < 1e-6,
              enZeroUnc.MonthlyLow + " vs " + enZeroUnc.MonthlyHigh);
        s.House["uUncertainty"] = 15; s.House["tempUncertainty"] = 1.5;

        // 9) Mantar solunum ısısı (evreye bağlı: meyvelendirme 8,5 W/kg > inkübasyon 4,5 W/kg)
        s.Mushroom = true; s.Harvest.LimitSubstrate = true; s.Fungus.Values["batchKg"] = 100; s.Fungus.Stage = "fruiting";
        var enMushF = Energy.Run(s, layout);
        double expF = 100 * (Mycology.Profiles["oyster"].RespFruitingWKg / 1000.0) * 24.0;
        Check("Mantar meyvelendirme solunum ısısı (türe özgü: İstiridye)", Math.Abs(enMushF.MetabolicHeat - expF) < 0.05,
              "Hesaplanan=" + enMushF.MetabolicHeat.ToString("0.00"));
        s.Fungus.Stage = "incubation";
        var enMushI = Energy.Run(s, layout);
        Check("Mantar inkübasyon solunum ısısı < meyvelendirme", enMushI.MetabolicHeat > 0 && enMushI.MetabolicHeat < enMushF.MetabolicHeat,
              "İnk=" + enMushI.MetabolicHeat.ToString("0.00") + " vs Meyv=" + enMushF.MetabolicHeat.ToString("0.00"));
        s.Fungus.Stage = "fruiting";

        // 10) Yüksek ısıl kütlede (500 000 kg) spin-up soğuk başlangıç bağımsızlığı
        var sCold = new StudioCase{ModelRevision=7}; sCold.House["mass"] = 500000; sCold.House["start"] = -10;
        var sHot  = new StudioCase{ModelRevision=7}; sHot.House["mass"]  = 500000; sHot.House["start"]  = 35;
        var repCold = Energy.RunRepresentativeDay(sCold, LayoutResult.Solve(sCold), 0);
        var repHot  = Energy.RunRepresentativeDay(sHot,  LayoutResult.Solve(sHot),  0);
        Check("Yüksek ısıl kütlede (500 t) spin-up başlangıç bağımsızlığı",
              Math.Abs(repCold.End - repHot.End) < 0.5,
              "Soğuk=" + repCold.End.ToString("0.00") + " °C vs Sıcak=" + repHot.End.ToString("0.00") + " °C");

        // 11) Tüm 25 bitki (istisnasız!) ve tüm 8 mantar profili + harvest.json bütünlüğü
        int okPlants = 0;
        foreach (var pk in Model.Data.plants.Keys) {
            s.Mushroom = false; s.Plant.Plant = pk;
            var lay = LayoutResult.Solve(s);
            var hr = Harvest.Estimate(s, lay);
            var ev = Model.Evaluate(s.Plant);
            if (ev.Error == null && HarvestCatalog.Data.Profiles.ContainsKey(pk) && hr.Year.Events.Count > 0 && hr.Year.High > 0) okPlants++;
        }
        Check("Tüm 25 bitki profili (istisnasız) + harvest.json bütünlüğü", okPlants == Model.Data.plants.Count, okPlants + "/" + Model.Data.plants.Count);

        int okMush = 0;
        foreach (var mk in Mycology.Profiles.Keys) {
            var sm = new StudioCase{ModelRevision=7};
            sm.Mushroom = true; sm.Fungus.Species = mk; sm.Fungus.Stage = "fruiting";
            foreach (var band in sm.Fungus.Bands(sm.ModelRevision)) {
                sm.Fungus.Values[band.Key] = band.Ceiling ? Math.Max(0, band.High * 0.5) : (band.Low + band.High) / 2.0;
            }
            var lay = LayoutResult.Solve(sm);
            var hr = Harvest.Estimate(sm, lay);
            if (HarvestCatalog.Data.Profiles.ContainsKey(mk) && hr.Year.Events.Count > 0 && hr.Year.High > 0 && sm.Fungus.Score(sm.ModelRevision) == 100) okMush++;
        }
        Check("Tüm 8 mantar profili (hedefte puan == 100) + harvest.json bütünlüğü", okMush == Mycology.Profiles.Count, okMush + "/" + Mycology.Profiles.Count);

        // 12) Yıllık uyum puanı, hasat ölçeklemesi ve fit==null uyarısı
        var sGood = new StudioCase{ModelRevision=7}; sGood.Mushroom = false; sGood.Plant.Plant = "lettuce";
        var layGood = LayoutResult.Solve(sGood);
        var fitGood = DayFit.EvaluateYear(sGood, layGood, Energy.Run(sGood, layGood));
        var hrGood = Harvest.Estimate(sGood, layGood, fitGood);
        var hrNull = Harvest.Estimate(sGood, layGood, null);
        Check("fit==null durumunda SuitabilityMissing bayrağı açık", hrNull.SuitabilityMissing && !hrGood.SuitabilityMissing, "Bayrak yanlış");

        var sBad = new StudioCase{ModelRevision=7}; sBad.Mushroom = false; sBad.Plant.Plant = "lettuce"; sBad.Plant.Values["ph"] = 3.5;
        var layBad = LayoutResult.Solve(sBad);
        var fitBad = DayFit.EvaluateYear(sBad, layBad, Energy.Run(sBad, layBad));
        var hrBad = Harvest.Estimate(sBad, layBad, fitBad);
        Check("Uyum puanı düştüğünde yıllık hasat kütlesi azalır",
              fitBad.AnnualMeanScore < fitGood.AnnualMeanScore && hrBad.Year.High < hrGood.Year.High,
              "Good=" + fitGood.AnnualMeanScore + " (" + hrGood.Year.High.ToString("0.0") + " kg) vs Bad=" + fitBad.AnnualMeanScore + " (" + hrBad.Year.High.ToString("0.0") + " kg)");

        // 13) .sera senaryo kaydet/aç bütünlük testi
        string tmpPath = Path.Combine(Path.GetTempPath(), "hidrolab_test_" + Guid.NewGuid().ToString("N") + ".sera");
        try {
            s.Mushroom = true; s.Month = 4; s.Fungus.Species = "shiitake";
            StudioCase.Save(tmpPath, s);
            var loaded = StudioCase.Load(tmpPath);
            Check(".sera kaydet/aç bütünlük testi", loaded.Mushroom && loaded.Month == 4 && loaded.Fungus.Species == "shiitake", "Uyuşmuyor");
        } finally { if (File.Exists(tmpPath)) File.Delete(tmpPath); }

        // 14) Çoklu şehir iklimi (Antalya Ocak ayı Ankara'dan belirgin sıcak & düşük ısıtma)
        var sAnk = new StudioCase{ModelRevision=7, City = "ankara", Month = 1 };
        var sAnt = new StudioCase{ModelRevision=7, City = "antalya", Month = 1 };
        var enAnk = Energy.Run(sAnk, LayoutResult.Solve(sAnk));
        var enAnt = Energy.Run(sAnt, LayoutResult.Solve(sAnt));
        Check("Çoklu şehir iklimi: Antalya Ocak ısıtma < Ankara", enAnt.Heat < enAnk.Heat, "Antalya=" + enAnt.Heat.ToString("0.0") + " vs Ankara=" + enAnk.Heat.ToString("0.0"));

        // 15) Türe özgü mantar solunumu: İstiridye > Reishi
        Check("Türe özgü mantar solunumu: İstiridye > Reishi",
              Mycology.Profiles["oyster"].RespFruitingWKg > Mycology.Profiles["reishi"].RespFruitingWKg,
              Mycology.Profiles["oyster"].RespFruitingWKg + " vs " + Mycology.Profiles["reishi"].RespFruitingWKg);

        // 16) Monte Carlo ağırlık duyarlılığı analizi
        var ws = Model.AnalyzeWeightSensitivity(new StudioCase().Plant, 200);
        Check("Monte Carlo ağırlık duyarlılığı geçerli aralık", ws.MinScore >= 0 && ws.MinScore <= ws.MaxScore && ws.MaxScore <= 100 && !string.IsNullOrEmpty(ws.WeakestGroup),
              ws.MinScore + "–" + ws.MaxScore);

        // 17) Saha kalibrasyon CSV (birebir eşleşmede RMSE == 0)
        string exactCsv = "saat,sicaklik_C\n0," + enAnk.Indoor[0].ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + "\n12," + enAnk.Indoor[48].ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
        var calRes = CalibrationResult.CompareCsv(exactCsv, enAnk);
        Check("Saha kalibrasyon CSV RMSE doğrulaması", calRes.Points == 2 && calRes.RmseC < 0.01, "RMSE=" + calRes.RmseC);

        // 18) Türkçe ondalık virgüllü + SS:DD kalibrasyon CSV testi ve reddedilen satır raporu
        string trCsv = "saat;sicaklik_C\n00:00;" + enAnk.Indoor[0].ToString("0.0", new System.Globalization.CultureInfo("tr-TR"))
                     + "\n12:30;" + enAnk.Indoor[50].ToString("0.0", new System.Globalization.CultureInfo("tr-TR"))
                     + "\nhatali_saat;22,5\n14:00;abc";
        var trCal = CalibrationResult.CompareCsv(trCsv, enAnk);
        Check("Türkçe CSV (; ve ondalık virgül + SS:DD) doğru ayrıştırma",
              trCal.Points == 2 && trCal.RmseC < 0.06 && trCal.SkippedRows.Count == 2,
              "Okunan=" + trCal.Points + ", RMSE=" + trCal.RmseC.ToString("0.000") + ", Reddedilen=" + trCal.SkippedRows.Count);

        // 19) Spin-up enerji toplamlarının 60 güne şişmediğinin doğrulanması
        var repJan = Energy.RunRepresentativeDay(sAnk, LayoutResult.Solve(sAnk), 0);
        double singleDayRef = enAnk.Monthly / Ankara.Days[0];
        Check("Spin-up tek gün enerji tutarlılığı (şişme yok)",
              repJan.Monthly > 0 && repJan.Monthly < singleDayRef * 2.5,
              "RepDay=" + repJan.Monthly.ToString("0.0") + " kWh vs 1-gün ref=" + singleDayRef.ToString("0.0") + " kWh");

        // 20) Mantar RespUncertaintyPct belirsizlik bandına gerçek etkisi (U=0, dT=0 iken bile)
        var sResp = new StudioCase{ModelRevision=7, Mushroom = true, Month = 7 };
        sResp.Harvest.LimitSubstrate = true; sResp.Fungus.Values["batchKg"] = 500;
        sResp.House["uUncertainty"] = 0; sResp.House["tempUncertainty"] = 0;
        var enResp = Energy.Run(sResp, LayoutResult.Solve(sResp));
        Check("Mantar RespUncertaintyPct belirsizlik bandını etkiler",
              enResp.MonthlyHigh > enResp.MonthlyLow + 0.1,
              "Low=" + enResp.MonthlyLow.ToString("0.00") + " vs High=" + enResp.MonthlyHigh.ToString("0.00"));

        // 21) Tüm illerde ayrı sıcaklık ve ışınım provenans etiketleri mevcut
        bool allProv = ClimateCatalog.Cities.Values.All(c => !string.IsNullOrEmpty(c.TempSource) && !string.IsNullOrEmpty(c.RadiationSource));
        Check("Tüm 5 ilde ayrı TempSource ve RadiationSource provenansı", allProv, "Eksik kaynak etiketi");

        var optical = new StudioCase{ModelRevision=7};
        optical.Plant.LightMode = "map";
        optical.Plant.Values["farDistance"] = optical.Plant.Values["reference"];
        var opticalLayout = LayoutResult.Solve(optical);
        var invalidFit = DayFit.EvaluateYear(optical, opticalLayout, Energy.Run(optical, opticalLayout));
        var invalidHarvest = Harvest.Estimate(optical, opticalLayout, invalidFit);
        Check("Geçersiz ışıkta hasat tarihleri korunur ve verim ölçüm bekler",
            invalidFit == null && invalidHarvest.Year.Events.Count > 0 && double.IsNaN(invalidHarvest.Year.High)
            && invalidHarvest.YieldText(invalidHarvest.Year.Low, invalidHarvest.Year.High) == "Ölçüm gerekli", "Geçersiz tahmin");

        var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();
        var oldPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".sera");
        try {
            foreach (int version in new[] { 3, 4 }) {
                var older = new StudioCase{ModelRevision=7, Format = version, Month = 4 };
                older.House["width"] = 10;
                older.House.Remove("uUncertainty");
                older.House.Remove("tempUncertainty");
                older.Harvest.SeasonDays = 120;
                var fields = serializer.Deserialize<System.Collections.Generic.Dictionary<string,object>>(serializer.Serialize(older));
                if (version == 3) fields.Remove("Harvest");
                File.WriteAllText(oldPath, serializer.Serialize(fields));
                var restored = StudioCase.Load(oldPath);
                Check("Önceki .sera biçimi " + version + " ile iklim varsayımları ve kullanıcı girdileri",
                    restored.House["width"] == 10 && restored.Month == 4 && restored.House["uUncertainty"] == 15
                    && restored.House["tempUncertainty"] == 1.5 && restored.Harvest.SeasonDays == (version == 3 ? 180 : 120), "Aktarım eksik");
            }
        } finally { if (File.Exists(oldPath)) File.Delete(oldPath); }

        Console.WriteLine();
        Console.WriteLine(failed == 0 ? "Tüm kontroller geçti." : failed + " kontrol başarısız.");
        Environment.Exit(failed == 0 ? 0 : 1);
    }
}
