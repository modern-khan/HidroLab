using System;
using System.IO;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace HidroLab {
    public sealed partial class StudioForm {
        string savedScenario;
        string ScenarioText(){return new JavaScriptSerializer().Serialize(s);}
        bool HasChanges(){return savedScenario!=null&&savedScenario!=ScenarioText();}
        void MarkSaved(){savedScenario=ScenarioText();UpdateTitle();}
        void UpdateTitle(){
            string name=pathName==null?"Yeni senaryo":Path.GetFileName(pathName);
            Text="HidroLab "+Catalog.Version+" RC1 • Ön sürüm • "+ClimateCatalog.For(s.City).Name+" Sera Stüdyosu  |  "+name+(HasChanges()?"  •  Kaydedilmedi":"");
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys key){
            if(key==(Keys.Control|Keys.N)){NewScenario();return true;}
            if(key==(Keys.Control|Keys.O)){Open();return true;}
            if(key==(Keys.Control|Keys.S)){Save();return true;}
            return base.ProcessCmdKey(ref msg,key);
        }
        bool ConfirmChanges(){
            if(!HasChanges())return true;
            var answer=MessageBox.Show(this,"Senaryodaki değişiklikleri kaydetmek ister misiniz?\n\nHayır seçerseniz kaydedilmemiş değişiklikler silinir.",
                "Kaydedilmemiş değişiklikler",MessageBoxButtons.YesNoCancel,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button1);
            return answer==DialogResult.No||(answer==DialogResult.Yes&&Save());
        }
        void SetScenario(StudioCase value,string path){
            var old=s;var oldPath=pathName;
            try{
                s=value;pathName=path;BindAll();
                tabs.SelectedTab=planPage;scene.Preset(0);
                settingsOnSmall=false;FitHarvest();MarkSaved();
            }catch{
                s=old;pathName=oldPath;BindAll();throw;
            }
        }
        void NewScenario(){if(ConfirmChanges())SetScenario(new StudioCase(),null);}
        bool Save(){
            using(var d=new SaveFileDialog{Filter="Sera senaryosu (*.sera)|*.sera",DefaultExt="sera",AddExtension=true,OverwritePrompt=true,
                    FileName=pathName==null?ClimateCatalog.For(s.City).Name+" sera senaryosu":Path.GetFileNameWithoutExtension(pathName)}){
                if(pathName!=null)d.InitialDirectory=Path.GetDirectoryName(pathName);
                if(d.ShowDialog(this)!=DialogResult.OK)return false;
                try{
                    StudioCase.Save(d.FileName,s);pathName=d.FileName;MarkSaved();
                    status.Text="Senaryo kaydedildi   ·   "+d.FileName;return true;
                }catch(Exception ex){MessageBox.Show(this,ex.Message,"Senaryo kaydedilemedi");return false;}
            }
        }
        void Open(){
            using(var d=new OpenFileDialog{Filter="HidroLab senaryoları (*.sera;*.hidro;*.json)|*.sera;*.hidro;*.json|Tüm dosyalar (*.*)|*.*"}){
                if(d.ShowDialog(this)!=DialogResult.OK||!ConfirmChanges())return;
                try{SetScenario(StudioCase.Load(d.FileName),d.FileName);}
                catch(Exception ex){MessageBox.Show(this,ex.Message,"Senaryo açılamadı");}
            }
        }
    }
}
