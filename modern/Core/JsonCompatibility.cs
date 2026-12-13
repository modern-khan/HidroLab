using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

// Only the three serialization operations used by the existing shared sources.
// This file is compiled exclusively in modern .NET, never in the Framework EXE.
namespace System.Web.Script.Serialization {
    public sealed class JavaScriptSerializer {
        public int MaxJsonLength { get; set; }=2097152;
        static readonly JsonSerializerOptions Options=CreateOptions();
        static JsonSerializerOptions CreateOptions(){
            var resolver=new DefaultJsonTypeInfoResolver();
            resolver.Modifiers.Add(info=>{
                if(info.Kind==JsonTypeInfoKind.Object&&info.CreateObject==null&&info.Type.IsClass&&!info.Type.IsAbstract){
                    var constructor=info.Type.GetConstructor(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,Type.EmptyTypes,null);
                    if(constructor!=null)info.CreateObject=()=>constructor.Invoke(null);
                }
            });
            var options=new JsonSerializerOptions{IncludeFields=true,IgnoreReadOnlyProperties=true,MaxDepth=64,TypeInfoResolver=resolver};
            options.Converters.Add(new UntypedConverter());
            return options;
        }
        void CheckLength(string json){if(json==null||json.Length>MaxJsonLength)throw new InvalidDataException("JSON boyutu sınırı aşıyor.");}
        public string Serialize(object value){
            string json=JsonSerializer.Serialize(value,value==null?typeof(object):value.GetType(),Options);
            CheckLength(json);return json;
        }
        public T Deserialize<T>(string json){CheckLength(json);return JsonSerializer.Deserialize<T>(json,Options);}
        public T ConvertToType<T>(object value){return Deserialize<T>(Serialize(value));}
        // JavaScriptSerializer produces ordinary dictionaries/arrays/scalars, not JsonElement.
        sealed class UntypedConverter:JsonConverter<object> {
            public override object Read(ref Utf8JsonReader reader,Type type,JsonSerializerOptions options){
                switch(reader.TokenType){
                    case JsonTokenType.Null:return null;
                    case JsonTokenType.True:return true;
                    case JsonTokenType.False:return false;
                    case JsonTokenType.String:return reader.GetString();
                    case JsonTokenType.Number:
                        if(reader.TryGetInt32(out int i))return i;
                        if(reader.TryGetInt64(out long l))return l;
                        return reader.GetDouble();
                    case JsonTokenType.StartArray:
                        var list=new List<object>();
                        while(reader.Read()&&reader.TokenType!=JsonTokenType.EndArray)list.Add(Read(ref reader,typeof(object),options));
                        if(reader.TokenType!=JsonTokenType.EndArray)throw new JsonException("Incomplete array");
                        return list.ToArray();
                    case JsonTokenType.StartObject:
                        var map=new Dictionary<string,object>();
                        while(reader.Read()&&reader.TokenType!=JsonTokenType.EndObject){
                            if(reader.TokenType!=JsonTokenType.PropertyName)throw new JsonException("Expected key");
                            string key=reader.GetString();if(!reader.Read())throw new JsonException("Missing value");
                            map[key]=Read(ref reader,typeof(object),options);
                        }
                        if(reader.TokenType!=JsonTokenType.EndObject)throw new JsonException("Incomplete object");
                        return map;
                    default:throw new JsonException("Invalid JSON token");
                }
            }
            public override void Write(Utf8JsonWriter writer,object value,JsonSerializerOptions options){
                if(value==null){writer.WriteNullValue();return;}
                Type type=value.GetType();
                if(type==typeof(object)){writer.WriteStartObject();writer.WriteEndObject();return;}
                JsonSerializer.Serialize(writer,value,type,options);
            }
        }
    }
}
