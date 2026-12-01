// Convert NOAA GSOD station-year CSVs to the offline daily weather archive.
import fs from 'node:fs';
import path from 'node:path';
import {gzipSync} from 'node:zlib';
const stations={ankara:['17128099999','Ankara Esenboğa'],antalya:['17300099999','Antalya Havalimanı'],izmir:['17219099999','İzmir Adnan Menderes'],konya:['17244099999','Konya Havalimanı'],istanbul:['17060099999','İstanbul Atatürk']};
const input=process.argv[2], output=process.argv[3];
if (!input || !output) throw Error('node ci/pack-weather.mjs <GSOD CSV directory> <daily-weather.gz>');
const rows=[];
const radiationKey='ALLSKY_SFC_SW_DWN';
for (const [city,[station,name]] of Object.entries(stations)) {
  const radiation=JSON.parse(fs.readFileSync(path.join(input,'hidrolab-power-'+city+'.json'),'utf8'));
  if(radiation.header.time_standard!=='UTC'||radiation.parameters[radiationKey].units!=='kW-hr/m^2/day') throw Error('Işınım birimi veya gün sınırı geçersiz: '+city);
  let count=0,years=0;
  for(let year=1991;year<=2020;year++){
    const file=path.join(input,'gsod-'+station+'-'+year+'.csv');
    if(!fs.existsSync(file)) continue;
    const lines=fs.readFileSync(file,'utf8').trim().split(/\r?\n/);
    const cells=line=>Array.from(line.matchAll(/"((?:[^"]|"")*)"/g),m=>m[1]);
    const keys=cells(lines[0]);const before=count;
    for(const line of lines.slice(1)){
      const parts=cells(line);const field=k=>parts[keys.indexOf(k)];
      const raw=['MIN','MAX','DEWP','TEMP'].map(k=>Number(field(k)));
      if(field('STATION')!==station || !field('DATE').startsWith(year+'-') || raw.some(n=>!Number.isFinite(n)||n===9999.9) || +field('TEMP_ATTRIBUTES')<4 || +field('DEWP_ATTRIBUTES')<4 || raw[0]>raw[1]) continue;
      const celsius=raw.map(n=>Math.round((n-32)*50/9));
      const solar=radiation.properties.parameter[radiationKey][field('DATE').replaceAll('-','')];
      if(typeof solar!=='number'||!Number.isFinite(solar)||solar<0||solar>15)continue;
      rows.push([city,station,name,field('DATE'),...celsius,Math.round(solar*10000)].join('|'));count++;
    }
    if(count>before)years++;
  }
  if(years<20) throw Error('Yetersiz istasyon geçmişi '+city);
  console.log(city,years,count);
}
fs.writeFileSync(output,gzipSync(rows.join('\n')+'\n',{level:9}));
