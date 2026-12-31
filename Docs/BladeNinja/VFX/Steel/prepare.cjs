// 从原始拟音中提取单声道刀声。日常重建只需同目录下的七个采样。
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const regions={
  guard:[.10,.2814,.56],draw:[1.81,2.0254,2.24],left:[3.60,3.7116,3.87],
  right:[4.19,4.3028,4.47],clash:[4.66,4.7362,5.10],sweep:[6.75,6.9738,7.18],lock:[8.66,8.8037,9.13]
};
if(require.main===module){
  const src=fs.readFileSync(process.argv[2]),sr=48000;
  assert.deepEqual([src.toString('ascii',36,40),src.readUInt16LE(22),src.readUInt32LE(24),src.readUInt16LE(34)],['data',2,sr,16]);
  for(const [name,[start,,end]] of Object.entries(regions)){
    const data=new Float32Array(Math.round((end-start)*sr));
    let peak=0;
    for(let i=0;i<data.length;i++){
      const j=44+4*(Math.round(start*sr)+i);
      data[i]=(src.readInt16LE(j)+src.readInt16LE(j+2))*.5;
      peak=Math.max(peak,Math.abs(data[i]));
    }
    assert.ok(peak>0);
    const wav=Buffer.alloc(44+data.length*2);
    src.copy(wav,0,0,44);wav.writeUInt32LE(wav.length-8,4);wav.writeUInt16LE(1,22);
    wav.writeUInt32LE(sr*2,28);wav.writeUInt16LE(2,32);wav.writeUInt32LE(wav.length-44,40);
    data.forEach((v,i)=>wav.writeInt16LE(Math.round(v/peak*30000*Math.min(1,i/300,(data.length-i)/1500)),44+2*i));
    fs.writeFileSync(path.join(__dirname,name+'.wav'),wav);
  }
}
module.exports=regions;
