using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Web.Script.Serialization;

namespace HidroLab {
    public sealed class Citation {
        public string title, url;
        public int? year;
    }
    public sealed class DataUncertainty {
        public string kind;
        public double amount;
    }
    public sealed class Parameter {
        public object value;
        public string unit, source, name;
        public double?[] range;
        public int? year;
        public DataUncertainty uncertainty;
        public double? step, tolerance;
        public string[] references;
        public double[] Numbers() {
            var sequence=value as IEnumerable;
            return sequence==null ? new[]{Convert.ToDouble(value,CultureInfo.InvariantCulture)}
                : sequence.Cast<object>().Select(n=>Convert.ToDouble(n,CultureInfo.InvariantCulture)).ToArray();
        }
    }
    public sealed class CatalogDocument {
        public int schemaVersion;
        public string modelVersion, dataVersion;
        public Dictionary<string,Citation> sources;
        public Dictionary<string,Parameter> parameters;
        public Dictionary<string,string[]> groups;
        public Dictionary<string,object> views;
    }
    public static class Catalog {
        static readonly JavaScriptSerializer Serializer=new JavaScriptSerializer { MaxJsonLength=4000000 };
        public static readonly CatalogDocument Data;
        public static readonly Dictionary<string,string[]> Bibliography;
        static readonly Dictionary<string,object> expanded;
        static Catalog() {
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("catalog.json"))
            using(var reader=new StreamReader(stream)) Data=Serializer.Deserialize<CatalogDocument>(reader.ReadToEnd());
            if(Data.schemaVersion!=1)throw new InvalidDataException("Katalog şeması desteklenmiyor.");
            foreach(var pair in Data.parameters) {
                var p=pair.Value;
                if(p.range==null||p.range.Length!=2||p.range[0]>p.range[1]||String.IsNullOrWhiteSpace(p.unit)||!Data.sources.ContainsKey(p.source)
                    ||p.value==null||p.value is string||p.value is bool||p.step<=0||p.tolerance<0||p.uncertainty!=null&&p.uncertainty.amount<0
                    ||p.references!=null&&p.references.Any(r=>!Data.sources.ContainsKey(r)))
                    throw new InvalidDataException("Parametre tanımı geçersiz: "+pair.Key);
                double[] numbers=p.Numbers();
                if(numbers.Length==0||numbers.Any(n=>double.IsNaN(n)||double.IsInfinity(n)||n<p.range[0]||n>p.range[1]))
                    throw new InvalidDataException("Parametre aralığı geçersiz: "+pair.Key);
            }
            Bibliography=Data.sources.ToDictionary(x=>x.Key,x=>new[]{x.Value.title,x.Value.url??""});
            foreach(var group in Data.groups)
                if(group.Value.Distinct().Count()!=group.Value.Length||group.Value.Any(k=>!Data.parameters.ContainsKey(group.Key+"."+k)))
                    throw new InvalidDataException("Girdi grubu geçersiz: "+group.Key);
            expanded=Data.views.ToDictionary(v=>v.Key,v=>Expand(v.Value));
        }
        static object Expand(object node) {
            var text=node as string;
            if(text!=null) return text.StartsWith("@",StringComparison.Ordinal)?Data.parameters[text.Substring(1)].value:text;
            var map=node as IDictionary<string,object>;
            if(map!=null)return map.ToDictionary(x=>x.Key,x=>Expand(x.Value));
            var list=node as IEnumerable;
            if(list!=null)return list.Cast<object>().Select(Expand).ToArray();
            if(node!=null&&!(node is bool))throw new InvalidDataException("Katalogda üstverisiz sayı bulundu.");
            return node;
        }
        public static T View<T>(string name){return Serializer.ConvertToType<T>(expanded[name]);}
        public static double Number(string key){return Convert.ToDouble(Data.parameters[key].value,CultureInfo.InvariantCulture);}
        public static double[] Band(string key){return Data.parameters[key].Numbers();}
        public static bool Allows(string key,double value){
            var p=Data.parameters[key];
            return !double.IsNaN(value)&&!double.IsInfinity(value)&&(!p.range[0].HasValue||value>=p.range[0])&&(!p.range[1].HasValue||value<=p.range[1]);
        }
        public static Input InputFor(string group,string key,string label=null){
            var p=Data.parameters[group+"."+key];
            return new Input(key,label??p.name,p.unit=="1"?"":p.unit,p.range[0].Value,p.range[1].Value,p.step.Value,Number(group+"."+key));
        }
        public static Input[] Inputs(string group){return Data.groups[group].Select(k=>InputFor(group,k)).ToArray();}
        public static object[] Field(string group,string key){
            var i=InputFor(group,key);
            var p=Data.parameters[group+"."+key];
            return p.tolerance.HasValue?new object[]{i.Name,i.Unit,i.Min,i.Max,i.Step,p.tolerance.Value}:new object[]{i.Name,i.Unit,i.Min,i.Max,i.Step};
        }
        public static string Version {get{return Data.modelVersion+"."+Data.dataVersion;}}
    }
}
