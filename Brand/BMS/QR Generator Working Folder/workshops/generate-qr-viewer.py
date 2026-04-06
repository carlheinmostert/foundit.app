#!/usr/bin/env python3
"""
Generate a QR code viewer HTML from a workshop config JSON.

Usage:
    python3 generate-qr-viewer.py <variant-slug>

Example:
    python3 generate-qr-viewer.py brand-standard

Reads:  workshops/<slug>/qr-config.json
Writes: workshops/<slug>/qr-viewer.html
"""

import json, sys, os
from datetime import date

if len(sys.argv) < 2:
    print("Usage: python3 generate-qr-viewer.py <variant-slug>")
    sys.exit(1)

slug = sys.argv[1]
script_dir = os.path.dirname(os.path.abspath(__file__))
workshop_dir = os.path.join(script_dir, "workshops", slug)
json_path = os.path.join(workshop_dir, "qr-config.json")
html_path = os.path.join(workshop_dir, "qr-viewer.html")

if not os.path.exists(json_path):
    print(f"Error: {json_path} not found")
    sys.exit(1)

with open(json_path, 'r') as f:
    config = json.load(f)

config_json = json.dumps(config, indent=2)

# The HTML template with the embedded config
html = f'''<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <meta http-equiv="Cache-Control" content="no-cache, no-store, must-revalidate">
    <title>QR Viewer — {config["variant"]}</title>
    <link href="https://fonts.googleapis.com/css2?family=Fraunces:ital,wght@0,400;0,600;0,700;1,600&family=DM+Sans:wght@300;400;500;600;700&display=swap" rel="stylesheet">
    <style>
        :root {{ --navy:#0d1f3c; --black:#080f1e; --lime:#7fff4f; --cream:#f5f0e8; --white:#ffffff; --grey:#8a8f9a; }}
        * {{ margin:0; padding:0; box-sizing:border-box; }}
        body {{ font-family:'DM Sans',sans-serif; background:var(--cream); color:var(--navy); padding:40px 20px 80px; }}
        .page-title {{ font-family:'Fraunces',serif; font-size:32px; font-weight:700; text-align:center; margin-bottom:2px; }}
        .page-sub {{ text-align:center; color:var(--grey); font-size:14px; margin-bottom:8px; }}
        .page-meta {{ text-align:center; font-size:11px; color:var(--grey); margin-bottom:32px; }}
        .page-meta span {{ background:var(--navy); color:var(--lime); padding:2px 8px; border-radius:6px; font-weight:600; margin-right:8px; }}
        .url-toggle {{ display:flex; justify-content:center; gap:8px; margin-bottom:24px; flex-wrap:wrap; align-items:center; }}
        .url-toggle label {{ font-size:13px; font-weight:600; margin-right:8px; }}
        .url-btn {{ padding:7px 14px; border:2px solid var(--navy); border-radius:10px; background:transparent; font-family:'DM Sans',sans-serif; font-size:12px; font-weight:600; color:var(--navy); cursor:pointer; transition:all 0.2s; }}
        .url-btn.active {{ background:var(--navy); color:var(--lime); }}
        .url-btn:hover:not(.active) {{ background:rgba(13,31,60,0.08); }}
        .current-url {{ display:block; text-align:center; font-family:monospace; font-size:11px; color:var(--grey); margin-top:6px; }}
        .qr-row {{ display:flex; gap:24px; align-items:flex-end; flex-wrap:wrap; border-radius:14px; padding:22px; max-width:1200px; margin:0 auto 32px; }}
        .qr-cell {{ text-align:center; flex-shrink:0; }}
        .qr-cell canvas {{ border-radius:6px; display:block; }}
        .dot-text-wrap {{ margin-top:0; display:flex; justify-content:center; }}
        .dot-text-wrap canvas {{ border-radius:0 !important; }}
        .asset-meta {{ margin-top:14px; padding-top:8px; border-top:1px solid rgba(128,128,128,0.12); text-align:center; }}
        .meta-label {{ font-size:10px; font-weight:600; color:var(--grey); }}
        .meta-px {{ font-size:9px; font-family:monospace; color:#b0aaa0; margin-top:1px; }}
        .download-row {{ display:flex; gap:5px; justify-content:center; margin-top:5px; }}
        .dl-btn {{ padding:2px 7px; border-radius:5px; border:1.5px solid; font-family:'DM Sans',sans-serif; font-size:9px; font-weight:600; cursor:pointer; transition:opacity 0.2s; background:transparent; }}
        .dl-btn:hover {{ opacity:0.7; }}
        /* Config panel */
        .config-toggle {{ display:block; margin:32px auto 0; padding:8px 20px; border:2px solid var(--navy); border-radius:10px; background:transparent; font-family:'DM Sans',sans-serif; font-size:12px; font-weight:600; color:var(--navy); cursor:pointer; }}
        .config-panel {{ max-width:700px; margin:16px auto 0; background:var(--navy); color:var(--cream); border-radius:14px; padding:24px; display:none; }}
        .config-panel.open {{ display:block; }}
        .config-panel h3 {{ font-family:'Fraunces',serif; font-size:16px; color:var(--white); margin-bottom:12px; }}
        .config-panel pre {{ background:#0a1628; padding:16px; border-radius:8px; font-size:11px; line-height:1.5; overflow-x:auto; color:var(--lime); white-space:pre-wrap; word-break:break-all; }}
        .config-panel .copy-btn {{ margin-top:8px; padding:6px 14px; border:1.5px solid var(--lime); border-radius:8px; background:transparent; color:var(--lime); font-family:'DM Sans',sans-serif; font-size:11px; font-weight:600; cursor:pointer; }}
        .config-panel .copy-btn:hover {{ background:rgba(127,255,79,0.1); }}
    </style>
</head>
<body>

<script type="application/json" id="qr-config">
{config_json}
</script>

<div class="page-title">{config["text"]["brandName"].lower()}</div>
<p class="page-sub">QR Code Variant — {config["variant"]}</p>
<p class="page-meta"><span>v{config["version"]}</span>Generated {date.today().isoformat()}</p>

<div class="url-toggle">
    <label>Encoded URL:</label>
    <span id="urlButtons"></span>
    <span class="current-url" id="currentUrlDisplay"></span>
</div>

<div class="qr-row" id="qrRow"></div>

<button class="config-toggle" onclick="document.getElementById('configPanel').classList.toggle('open')">Toggle Config</button>
<div class="config-panel" id="configPanel">
    <h3>Embedded JSON Config</h3>
    <pre id="configDisplay"></pre>
    <button class="copy-btn" onclick="copyConfig()">Copy JSON</button>
</div>

<script>
''' + r'''
// QR Library (Kazuhiko Arase, MIT)
var qrcode=function(){var qrcode=function(typeNumber,errorCorrectionLevel){var PAD0=0xEC,PAD1=0x11,_typeNumber=typeNumber,_errorCorrectionLevel=QRErrorCorrectionLevel[errorCorrectionLevel],_modules=null,_moduleCount=0,_dataCache=null,_dataList=[],_this={},_test=function(row,col){return _modules[row][col]},_getModuleCount=function(){return _moduleCount},_make=function(){if(_typeNumber<1){var typeNumber=1;for(typeNumber=1;typeNumber<40;typeNumber++){var rsBlocks=QRRSBlock.getRSBlocks(typeNumber,_errorCorrectionLevel);var buffer=new QRBitBuffer();for(var i=0;i<_dataList.length;i++){var data=_dataList[i];buffer.put(data.getMode(),4);buffer.put(data.getLength(),QRUtil.getLengthInBits(data.getMode(),typeNumber));data.write(buffer)}var totalDataCount=0;for(var i=0;i<rsBlocks.length;i++){totalDataCount+=rsBlocks[i].dataCount}if(buffer.getLengthInBits()<=totalDataCount*8)break}_typeNumber=typeNumber}_makeImpl(false,_getBestMaskPattern())},_makeImpl=function(test,maskPattern){_moduleCount=_typeNumber*4+17;_modules=function(moduleCount){var modules=new Array(moduleCount);for(var row=0;row<moduleCount;row+=1){modules[row]=new Array(moduleCount);for(var col=0;col<moduleCount;col+=1){modules[row][col]=null}}return modules}(_moduleCount);_setupPositionProbePattern(0,0);_setupPositionProbePattern(_moduleCount-7,0);_setupPositionProbePattern(0,_moduleCount-7);_setupPositionAdjustPattern();_setupTimingPattern();_setupTypeInfo(test,maskPattern);if(_typeNumber>=7){_setupTypeNumber(test)}if(_dataCache==null){_dataCache=_createData(_typeNumber,_errorCorrectionLevel,_dataList)}_mapData(_dataCache,maskPattern)},_setupPositionProbePattern=function(row,col){for(var r=-1;r<=7;r+=1){if(row+r<=-1||_moduleCount<=row+r)continue;for(var c=-1;c<=7;c+=1){if(col+c<=-1||_moduleCount<=col+c)continue;if((0<=r&&r<=6&&(c==0||c==6))||(0<=c&&c<=6&&(r==0||r==6))||(2<=r&&r<=4&&2<=c&&c<=4)){_modules[row+r][col+c]=true}else{_modules[row+r][col+c]=false}}}},_getBestMaskPattern=function(){var minLostPoint=0;var pattern=0;for(var i=0;i<8;i+=1){_makeImpl(true,i);var lostPoint=QRUtil.getLostPoint(_this);if(i==0||minLostPoint>lostPoint){minLostPoint=lostPoint;pattern=i}}return pattern},_setupTimingPattern=function(){for(var r=8;r<_moduleCount-8;r+=1){if(_modules[r][6]!=null)continue;_modules[r][6]=(r%2==0)}for(var c=8;c<_moduleCount-8;c+=1){if(_modules[6][c]!=null)continue;_modules[6][c]=(c%2==0)}},_setupPositionAdjustPattern=function(){var pos=QRUtil.getPatternPosition(_typeNumber);for(var i=0;i<pos.length;i+=1){for(var j=0;j<pos.length;j+=1){var row=pos[i];var col=pos[j];if(_modules[row][col]!=null)continue;for(var r=-2;r<=2;r+=1){for(var c=-2;c<=2;c+=1){if(r==-2||r==2||c==-2||c==2||(r==0&&c==0)){_modules[row+r][col+c]=true}else{_modules[row+r][col+c]=false}}}}}},_setupTypeNumber=function(test){var bits=QRUtil.getBCHTypeNumber(_typeNumber);for(var i=0;i<18;i+=1){var mod=(!test&&((bits>>i)&1)==1);_modules[Math.floor(i/3)][i%3+_moduleCount-8-3]=mod}for(var i=0;i<18;i+=1){var mod=(!test&&((bits>>i)&1)==1);_modules[i%3+_moduleCount-8-3][Math.floor(i/3)]=mod}},_setupTypeInfo=function(test,maskPattern){var data=(_errorCorrectionLevel<<3)|maskPattern;var bits=QRUtil.getBCHTypeInfo(data);for(var i=0;i<15;i+=1){var mod=(!test&&((bits>>i)&1)==1);if(i<6){_modules[i][8]=mod}else if(i<8){_modules[i+1][8]=mod}else{_modules[_moduleCount-15+i][8]=mod}}for(var i=0;i<15;i+=1){var mod=(!test&&((bits>>i)&1)==1);if(i<8){_modules[8][_moduleCount-i-1]=mod}else if(i<9){_modules[8][15-i-1+1]=mod}else{_modules[8][15-i-1]=mod}}_modules[_moduleCount-8][8]=(!test)},_mapData=function(data,maskPattern){var inc=-1;var row=_moduleCount-1;var bitIndex=7;var byteIndex=0;var maskFunc=QRUtil.getMaskFunction(maskPattern);for(var col=_moduleCount-1;col>0;col-=2){if(col==6)col-=1;while(true){for(var c=0;c<2;c+=1){if(_modules[row][col-c]==null){var dark=false;if(byteIndex<data.length){dark=(((data[byteIndex]>>>bitIndex)&1)==1)}if(maskFunc(row,col-c)){dark=!dark}_modules[row][col-c]=dark;bitIndex-=1;if(bitIndex==-1){byteIndex+=1;bitIndex=7}}}row+=inc;if(row<0||_moduleCount<=row){row-=inc;inc=-inc;break}}}};_this.addData=function(data,mode){mode=mode||'Byte';switch(mode){case'Byte':_dataList.push(new qrByte(data));break;default:throw'mode:'+mode}};_this.isDark=function(row,col){if(row<0||_moduleCount<=row||col<0||_moduleCount<=col){throw row+','+col}return _modules[row][col]};_this.getModuleCount=function(){return _moduleCount};_this.make=function(){_make()};return _this};qrcode.stringToBytes=function(s){var bytes=[];for(var i=0;i<s.length;i++){var c=s.charCodeAt(i);if(c<0x80){bytes.push(c)}else if(c<0x800){bytes.push(0xc0|(c>>>6));bytes.push(0x80|(c&0x3f))}else{bytes.push(0xe0|(c>>>12));bytes.push(0x80|((c>>>6)&0x3f));bytes.push(0x80|(c&0x3f))}}return bytes};var QRMode={MODE_8BIT_BYTE:4};var QRErrorCorrectionLevel={L:1,M:0,Q:3,H:2};var QRMaskPattern={PATTERN000:0};var QRUtil=function(){var PATTERN_POSITION_TABLE=[[],[6,18],[6,22],[6,26],[6,30],[6,34],[6,22,38],[6,24,42],[6,26,46],[6,28,50],[6,30,54],[6,32,58],[6,34,62],[6,26,46,66],[6,26,48,70],[6,26,50,74],[6,30,54,78],[6,30,56,82],[6,30,58,86],[6,34,62,90],[6,28,50,72,94],[6,26,50,74,98],[6,30,54,78,102],[6,28,54,80,106],[6,32,58,84,110],[6,30,58,86,114],[6,34,62,90,118],[6,26,50,74,98,122],[6,30,54,78,102,126],[6,26,52,78,104,130],[6,30,56,82,108,134],[6,34,60,86,112,138],[6,30,58,86,114,142],[6,34,62,90,118,146],[6,30,54,78,102,126,150],[6,24,50,76,102,128,154],[6,28,54,80,106,132,158],[6,32,58,84,110,136,162],[6,26,54,82,110,138,166],[6,30,58,86,114,142,170]];var G15=(1<<10)|(1<<8)|(1<<5)|(1<<4)|(1<<2)|(1<<1)|(1<<0);var G18=(1<<12)|(1<<11)|(1<<10)|(1<<9)|(1<<8)|(1<<5)|(1<<2)|(1<<0);var G15_MASK=(1<<14)|(1<<12)|(1<<10)|(1<<4)|(1<<1);var _this={};var getBCHDigit=function(data){var digit=0;while(data!=0){digit+=1;data>>>=1}return digit};_this.getBCHTypeInfo=function(data){var d=data<<10;while(getBCHDigit(d)-getBCHDigit(G15)>=0){d^=(G15<<(getBCHDigit(d)-getBCHDigit(G15)))}return((data<<10)|d)^G15_MASK};_this.getBCHTypeNumber=function(data){var d=data<<12;while(getBCHDigit(d)-getBCHDigit(G18)>=0){d^=(G18<<(getBCHDigit(d)-getBCHDigit(G18)))}return(data<<12)|d};_this.getPatternPosition=function(typeNumber){return PATTERN_POSITION_TABLE[typeNumber-1]};_this.getMaskFunction=function(maskPattern){switch(maskPattern){case 0:return function(i,j){return(i+j)%2==0};case 1:return function(i,j){return i%2==0};case 2:return function(i,j){return j%3==0};case 3:return function(i,j){return(i+j)%3==0};case 4:return function(i,j){return(Math.floor(i/2)+Math.floor(j/3))%2==0};case 5:return function(i,j){return(i*j)%2+(i*j)%3==0};case 6:return function(i,j){return((i*j)%2+(i*j)%3)%2==0};case 7:return function(i,j){return((i*j)%3+(i+j)%2)%2==0};default:throw'bad maskPattern:'+maskPattern}};_this.getLostPoint=function(qr){var moduleCount=qr.getModuleCount();var lostPoint=0;for(var row=0;row<moduleCount;row+=1){for(var col=0;col<moduleCount;col+=1){var sameCount=0;var dark=qr.isDark(row,col);for(var r=-1;r<=1;r+=1){if(row+r<0||moduleCount<=row+r)continue;for(var c=-1;c<=1;c+=1){if(col+c<0||moduleCount<=col+c)continue;if(r==0&&c==0)continue;if(dark==qr.isDark(row+r,col+c)){sameCount+=1}}}if(sameCount>5){lostPoint+=(3+sameCount-5)}}}for(var row=0;row<moduleCount-1;row+=1){for(var col=0;col<moduleCount-1;col+=1){var count=0;if(qr.isDark(row,col))count+=1;if(qr.isDark(row+1,col))count+=1;if(qr.isDark(row,col+1))count+=1;if(qr.isDark(row+1,col+1))count+=1;if(count==0||count==4){lostPoint+=3}}}for(var row=0;row<moduleCount;row+=1){for(var col=0;col<moduleCount-6;col+=1){if(qr.isDark(row,col)&&!qr.isDark(row,col+1)&&qr.isDark(row,col+2)&&qr.isDark(row,col+3)&&qr.isDark(row,col+4)&&!qr.isDark(row,col+5)&&qr.isDark(row,col+6)){lostPoint+=40}}}for(var col=0;col<moduleCount;col+=1){for(var row=0;row<moduleCount-6;row+=1){if(qr.isDark(row,col)&&!qr.isDark(row+1,col)&&qr.isDark(row+2,col)&&qr.isDark(row+3,col)&&qr.isDark(row+4,col)&&!qr.isDark(row+5,col)&&qr.isDark(row+6,col)){lostPoint+=40}}}var darkCount=0;for(var col=0;col<moduleCount;col+=1){for(var row=0;row<moduleCount;row+=1){if(qr.isDark(row,col)){darkCount+=1}}}var ratio=Math.abs(100*darkCount/moduleCount/moduleCount-50)/5;lostPoint+=ratio*10;return lostPoint};_this.getLengthInBits=function(mode,type){if(1<=type&&type<10){switch(mode){case QRMode.MODE_8BIT_BYTE:return 8;default:throw'mode:'+mode}}else if(type<27){switch(mode){case QRMode.MODE_8BIT_BYTE:return 16;default:throw'mode:'+mode}}else if(type<41){switch(mode){case QRMode.MODE_8BIT_BYTE:return 16;default:throw'mode:'+mode}}else{throw'type:'+type}};return _this}();var QRRSBlock=function(){var RS_BLOCK_TABLE=[[1,26,19],[1,26,16],[1,26,13],[1,26,9],[1,44,34],[1,44,28],[1,44,22],[1,44,16],[1,70,55],[1,70,44],[2,35,17],[2,35,13],[1,100,80],[2,50,32],[2,50,24],[4,25,9],[1,134,108],[2,67,43],[2,33,15,2,34,16],[2,33,11,2,34,12],[2,86,68],[4,43,27],[4,43,19],[4,43,15],[2,98,78],[4,49,31],[2,32,14,4,33,15],[4,39,13,1,40,14],[2,121,97],[2,60,38,2,61,39],[4,40,18,2,41,19],[4,40,14,2,41,15],[2,146,116],[3,58,36,2,59,37],[4,36,16,4,37,17],[4,36,12,4,37,13],[2,86,68,2,87,69],[4,69,43,1,70,44],[6,43,19,2,44,20],[6,43,15,2,44,16],[4,101,81],[1,80,50,4,81,51],[4,50,22,4,51,23],[3,36,12,8,37,13],[2,116,92,2,117,93],[6,58,36,2,59,37],[4,46,20,6,47,21],[7,42,14,4,43,15],[4,133,107],[8,59,37,1,60,38],[8,44,20,4,45,21],[12,33,11,4,34,12],[3,145,115,1,146,116],[4,64,40,5,65,41],[11,36,16,5,37,17],[11,36,12,5,37,13],[5,109,87,1,110,88],[5,65,41,5,66,42],[5,54,24,7,55,25],[11,36,12,7,37,13],[5,122,98,1,123,99],[7,73,45,3,74,46],[15,43,19,2,44,20],[3,45,15,13,46,16],[1,135,107,5,136,108],[10,74,46,1,75,47],[1,50,22,15,51,23],[2,42,14,17,43,15],[5,150,120,1,151,121],[9,69,43,4,70,44],[17,50,22,1,51,23],[2,42,14,19,43,15],[3,141,113,4,142,114],[3,70,44,11,71,45],[17,47,21,4,48,22],[9,39,13,16,40,14],[3,135,107,5,136,108],[3,67,41,13,68,42],[15,54,24,5,55,25],[15,43,15,10,44,16],[4,144,116,4,145,117],[17,68,42],[17,50,22,6,51,23],[19,46,16,6,47,17],[2,139,111,7,140,112],[17,74,46],[7,54,24,16,55,25],[34,37,13],[4,151,121,5,152,122],[4,75,47,14,76,48],[11,54,24,14,55,25],[16,45,15,14,46,16],[6,147,117,4,148,118],[6,73,45,14,74,46],[11,54,24,16,55,25],[30,46,16,2,47,17],[8,132,106,4,133,107],[8,75,47,13,76,48],[7,54,24,22,55,25],[22,45,15,13,46,16],[10,142,114,2,143,115],[19,74,46,4,75,47],[28,50,22,6,51,23],[33,46,16,4,47,17],[8,152,122,4,153,123],[22,73,45,3,74,46],[8,53,23,26,54,24],[12,45,15,28,46,16],[3,147,117,10,148,118],[3,73,45,23,74,46],[4,54,24,31,55,25],[11,45,15,31,46,16],[7,146,116,7,147,117],[21,73,45,7,74,46],[1,53,23,37,54,24],[19,45,15,26,46,16],[5,145,115,10,146,116],[19,75,47,10,76,48],[15,54,24,25,55,25],[23,45,15,25,46,16],[13,145,115,3,146,116],[2,74,46,29,75,47],[42,54,24,1,55,25],[23,45,15,28,46,16],[17,145,115],[10,74,46,23,75,47],[10,54,24,35,55,25],[19,45,15,35,46,16],[17,145,115,1,146,116],[14,74,46,21,75,47],[29,54,24,19,55,25],[11,45,15,46,46,16],[13,145,115,6,146,116],[14,74,46,23,75,47],[44,54,24,7,55,25],[59,46,16,1,47,17],[12,151,121,7,152,122],[12,75,47,26,76,48],[39,54,24,14,55,25],[22,45,15,41,46,16],[6,151,121,14,152,122],[6,75,47,34,76,48],[46,54,24,10,55,25],[2,45,15,64,46,16],[17,152,122,4,153,123],[29,74,46,14,75,47],[49,54,24,10,55,25],[24,45,15,46,46,16],[4,152,122,18,153,123],[13,74,46,32,75,47],[48,54,24,14,55,25],[42,45,15,32,46,16],[20,147,117,4,148,118],[40,75,47,7,76,48],[43,54,24,22,55,25],[10,45,15,67,46,16],[19,148,118,6,149,119],[18,75,47,31,76,48],[34,54,24,34,55,25],[20,45,15,61,46,16]];var qrRSBlock=function(totalCount,dataCount){var _this={};_this.totalCount=totalCount;_this.dataCount=dataCount;return _this};var _this={};var getRsBlockTable=function(typeNumber,errorCorrectionLevel){switch(errorCorrectionLevel){case QRErrorCorrectionLevel.L:return RS_BLOCK_TABLE[(typeNumber-1)*4+0];case QRErrorCorrectionLevel.M:return RS_BLOCK_TABLE[(typeNumber-1)*4+1];case QRErrorCorrectionLevel.Q:return RS_BLOCK_TABLE[(typeNumber-1)*4+2];case QRErrorCorrectionLevel.H:return RS_BLOCK_TABLE[(typeNumber-1)*4+3];default:return undefined}};_this.getRSBlocks=function(typeNumber,errorCorrectionLevel){var rsBlock=getRsBlockTable(typeNumber,errorCorrectionLevel);if(typeof rsBlock=='undefined'){throw'bad rs block @ typeNumber:'+typeNumber+'/errorCorrectionLevel:'+errorCorrectionLevel}var length=rsBlock.length/3;var list=[];for(var i=0;i<length;i+=1){var count=rsBlock[i*3+0];var totalCount=rsBlock[i*3+1];var dataCount=rsBlock[i*3+2];for(var j=0;j<count;j+=1){list.push(qrRSBlock(totalCount,dataCount))}}return list};return _this}();var qrByte=function(data){var _mode=QRMode.MODE_8BIT_BYTE;var _bytes=qrcode.stringToBytes(data);var _this={};_this.getMode=function(){return _mode};_this.getLength=function(){return _bytes.length};_this.write=function(buffer){for(var i=0;i<_bytes.length;i+=1){buffer.put(_bytes[i],8)}};return _this};var QRBitBuffer=function(){var _buffer=[];var _length=0;var _this={};_this.getBuffer=function(){return _buffer};_this.getLengthInBits=function(){return _length};_this.get=function(index){var bufIndex=Math.floor(index/8);return((_buffer[bufIndex]>>>(7-index%8))&1)==1};_this.put=function(num,length){for(var i=0;i<length;i+=1){_this.putBit(((num>>>(length-i-1))&1)==1)}};_this.putBit=function(bit){var bufIndex=Math.floor(_length/8);if(_buffer.length<=bufIndex){_buffer.push(0)}if(bit){_buffer[bufIndex]|=(0x80>>>(_length%8))}_length+=1};return _this};var _createData=function(typeNumber,errorCorrectionLevel,dataList){var rsBlocks=QRRSBlock.getRSBlocks(typeNumber,errorCorrectionLevel);var buffer=new QRBitBuffer();for(var i=0;i<dataList.length;i+=1){var data=dataList[i];buffer.put(data.getMode(),4);buffer.put(data.getLength(),QRUtil.getLengthInBits(data.getMode(),typeNumber));data.write(buffer)}var totalDataCount=0;for(var i=0;i<rsBlocks.length;i+=1){totalDataCount+=rsBlocks[i].dataCount}if(buffer.getLengthInBits()>totalDataCount*8){throw'code length overflow. ('+buffer.getLengthInBits()+'>'+totalDataCount*8+')'}if(buffer.getLengthInBits()+4<=totalDataCount*8){buffer.put(0,4)}while(buffer.getLengthInBits()%8!=0){buffer.putBit(false)}while(true){if(buffer.getLengthInBits()>=totalDataCount*8){break}buffer.put(0xEC,8);if(buffer.getLengthInBits()>=totalDataCount*8){break}buffer.put(0x11,8)}return _createBytes(buffer,rsBlocks)};var _createBytes=function(buffer,rsBlocks){var offset=0;var maxDcCount=0;var maxEcCount=0;var dcdata=new Array(rsBlocks.length);var ecdata=new Array(rsBlocks.length);for(var r=0;r<rsBlocks.length;r+=1){var dcCount=rsBlocks[r].dataCount;var ecCount=rsBlocks[r].totalCount-dcCount;maxDcCount=Math.max(maxDcCount,dcCount);maxEcCount=Math.max(maxEcCount,ecCount);dcdata[r]=new Array(dcCount);for(var i=0;i<dcdata[r].length;i+=1){dcdata[r][i]=0xff&buffer.getBuffer()[i+offset]}offset+=dcCount;var rsPoly=QRUtil.getErrorCorrectPolynomial(ecCount);var rawPoly=qrPolynomial(dcdata[r],rsPoly.getLength()-1);var modPoly=rawPoly.mod(rsPoly);ecdata[r]=new Array(rsPoly.getLength()-1);for(var i=0;i<ecdata[r].length;i+=1){var modIndex=i+modPoly.getLength()-ecdata[r].length;ecdata[r][i]=(modIndex>=0)?modPoly.getAt(modIndex):0}}var totalCodeCount=0;for(var i=0;i<rsBlocks.length;i+=1){totalCodeCount+=rsBlocks[i].totalCount}var data=new Array(totalCodeCount);var index=0;for(var i=0;i<maxDcCount;i+=1){for(var r=0;r<rsBlocks.length;r+=1){if(i<dcdata[r].length){data[index]=dcdata[r][i];index+=1}}}for(var i=0;i<maxEcCount;i+=1){for(var r=0;r<rsBlocks.length;r+=1){if(i<ecdata[r].length){data[index]=ecdata[r][i];index+=1}}}return data};var QRMath=function(){var EXP_TABLE=new Array(256);var LOG_TABLE=new Array(256);for(var i=0;i<8;i+=1){EXP_TABLE[i]=1<<i}for(var i=8;i<256;i+=1){EXP_TABLE[i]=EXP_TABLE[i-4]^EXP_TABLE[i-5]^EXP_TABLE[i-6]^EXP_TABLE[i-8]}for(var i=0;i<255;i+=1){LOG_TABLE[EXP_TABLE[i]]=i}var _this={};_this.glog=function(n){if(n<1){throw'glog('+n+')'}return LOG_TABLE[n]};_this.gexp=function(n){while(n<0){n+=255}while(n>=256){n-=255}return EXP_TABLE[n]};return _this}();QRUtil.getErrorCorrectPolynomial=function(errorCorrectLength){var a=qrPolynomial([1],0);for(var i=0;i<errorCorrectLength;i+=1){a=a.multiply(qrPolynomial([1,QRMath.gexp(i)],0))}return a};var qrPolynomial=function(num,shift){if(typeof num.length=='undefined'){throw num.length+'/'+shift}var _num=function(){var offset=0;while(offset<num.length&&num[offset]==0){offset+=1}var _num=new Array(num.length-offset+shift);for(var i=0;i<num.length-offset;i+=1){_num[i]=num[i+offset]}return _num}();var _this={};_this.getAt=function(index){return _num[index]};_this.getLength=function(){return _num.length};_this.multiply=function(e){var num=new Array(_this.getLength()+e.getLength()-1);for(var i=0;i<_this.getLength();i+=1){for(var j=0;j<e.getLength();j+=1){num[i+j]^=QRMath.gexp(QRMath.glog(_this.getAt(i))+QRMath.glog(e.getAt(j)))}}return qrPolynomial(num,0)};_this.mod=function(e){if(_this.getLength()-e.getLength()<0){return _this}var ratio=QRMath.glog(_this.getAt(0))-QRMath.glog(e.getAt(0));var num=new Array(_this.getLength());for(var i=0;i<_this.getLength();i+=1){num[i]=_this.getAt(i)}for(var i=0;i<e.getLength();i+=1){num[i]^=QRMath.gexp(QRMath.glog(e.getAt(i))+ratio)}return qrPolynomial(num,0).mod(e)};return _this};return qrcode}();

// ── Config from embedded JSON ──
const CONFIG = JSON.parse(document.getElementById('qr-config').textContent);
const C = CONFIG.colors;
const CHAR_W = 5, CHAR_H = 7, CHAR_GAP = 1;

const DOT_FONT = {
    'F': [0b11111,0b10000,0b10000,0b11110,0b10000,0b10000,0b10000],
    'O': [0b01110,0b10001,0b10001,0b10001,0b10001,0b10001,0b01110],
    'U': [0b10001,0b10001,0b10001,0b10001,0b10001,0b10001,0b01110],
    'N': [0b10001,0b11001,0b10101,0b10011,0b10001,0b10001,0b10001],
    'D': [0b11100,0b10010,0b10001,0b10001,0b10001,0b10010,0b11100],
    'T': [0b11111,0b00100,0b00100,0b00100,0b00100,0b00100,0b00100],
    'H': [0b10001,0b10001,0b10001,0b11111,0b10001,0b10001,0b10001],
    'A': [0b01110,0b10001,0b10001,0b11111,0b10001,0b10001,0b10001],
    'P': [0b11110,0b10001,0b10001,0b11110,0b10000,0b10000,0b10000],
    'L': [0b10000,0b10000,0b10000,0b10000,0b10000,0b10000,0b11111],
    'S': [0b01111,0b10000,0b10000,0b01110,0b00001,0b00001,0b11110],
    'R': [0b11110,0b10001,0b10001,0b11110,0b10100,0b10010,0b10001],
    'E': [0b11111,0b10000,0b10000,0b11110,0b10000,0b10000,0b11111],
    'I': [0b01110,0b00100,0b00100,0b00100,0b00100,0b00100,0b01110],
    'W': [0b10001,0b10001,0b10001,0b10101,0b10101,0b11011,0b10001],
    '.': [0b00000,0b00000,0b00000,0b00000,0b00000,0b01100,0b01100],
    ' ': [0b00000,0b00000,0b00000,0b00000,0b00000,0b00000,0b00000],
    '|': [0b00100,0b00100,0b00100,0b00100,0b00100,0b00100,0b00100],
};

let currentUrlIndex = 0;

function dot(ctx, x, y, r) { ctx.beginPath(); ctx.arc(x, y, r, 0, Math.PI*2); ctx.fill(); }

function drawRingCheck(ctx, cx, cy, size, dotR) {
    const logoR = size/2 - dotR;
    const gap = dotR * CONFIG.motif.ringGapMultiplier;
    const n = Math.max(8, Math.round(2*Math.PI*logoR / gap));
    ctx.fillStyle = C.ring;
    for (let i=0; i<n; i++) { const a=(i/n)*Math.PI*2-Math.PI/2; dot(ctx, cx+Math.cos(a)*logoR, cy+Math.sin(a)*logoR, dotR); }
    const s = logoR * CONFIG.motif.checkmarkScale;
    const p1={x:cx-s*0.55,y:cy+s*0.1}, p2={x:cx-s*0.05,y:cy+s*0.5}, p3={x:cx+s*0.65,y:cy-s*0.5};
    const cdr=Math.max(dotR*CONFIG.motif.checkmarkDotMultiplier,dotR+0.5), sp=cdr*CONFIG.motif.checkmarkSpacing;
    ctx.fillStyle = C.tick;
    const len1=Math.sqrt((p2.x-p1.x)**2+(p2.y-p1.y)**2);
    const len2=Math.sqrt((p3.x-p2.x)**2+(p3.y-p2.y)**2);
    const totalLen=len1+len2;
    const cnt=Math.max(4,Math.round(totalLen/sp));
    for(let i=0;i<=cnt;i++){
        const d=i/cnt*totalLen; let px,py;
        if(d<=len1){const t=d/len1;px=p1.x+(p2.x-p1.x)*t;py=p1.y+(p2.y-p1.y)*t;}
        else{const t=(d-len1)/len2;px=p2.x+(p3.x-p2.x)*t;py=p2.y+(p3.y-p2.y)*t;}
        dot(ctx,px,py,cdr);
    }
}

function renderDotTextCanvas(text, dotSize, color) {
    const totalCols = text.length*(CHAR_W+CHAR_GAP)-CHAR_GAP;
    const pad=1, cw=(totalCols+pad*2)*dotSize, ch=(CHAR_H+pad*2)*dotSize;
    const canvas=document.createElement('canvas');
    canvas.width=cw*2; canvas.height=ch*2;
    canvas.style.width=cw+'px'; canvas.style.height=ch+'px';
    const ctx=canvas.getContext('2d');
    ctx.fillStyle=color;
    const dr=dotSize*2*0.4;
    for(let ci=0;ci<text.length;ci++){
        const g=DOT_FONT[text[ci]];if(!g)continue;
        const xOff=(pad+ci*(CHAR_W+CHAR_GAP))*dotSize*2;
        for(let r=0;r<CHAR_H;r++){const bits=g[r];for(let c=0;c<CHAR_W;c++){if((bits>>(CHAR_W-1-c))&1){ctx.beginPath();ctx.arc(xOff+(c+0.5)*dotSize*2,(pad+r+0.5)*dotSize*2,dr,0,Math.PI*2);ctx.fill();}}}
    }
    return canvas;
}

function generateQR(url) { const q=qrcode(0,CONFIG.qr.errorCorrection); q.addData(url); q.make(); return q; }

function drawQR(canvas, qr, sizePx) {
    canvas.width=sizePx; canvas.height=sizePx;
    const ctx=canvas.getContext('2d'), mc=qr.getModuleCount(), margin=CONFIG.qr.margin, tm=mc+margin*2, cs=sizePx/tm;
    ctx.fillStyle=C.bg; ctx.fillRect(0,0,sizePx,sizePx);
    ctx.fillStyle=C.module;
    const r=Math.max(cs*CONFIG.qr.moduleCornerRadius,0.5);
    for(let row=0;row<mc;row++){for(let col=0;col<mc;col++){if(qr.isDark(row,col)){
        const x=(col+margin)*cs,y=(row+margin)*cs;
        if(cs<2){ctx.fillRect(x,y,cs,cs);}else{
            ctx.beginPath();ctx.moveTo(x+r,y);ctx.lineTo(x+cs-r,y);ctx.quadraticCurveTo(x+cs,y,x+cs,y+r);ctx.lineTo(x+cs,y+cs-r);ctx.quadraticCurveTo(x+cs,y+cs,x+cs-r,y+cs);ctx.lineTo(x+r,y+cs);ctx.quadraticCurveTo(x,y+cs,x,y+cs-r);ctx.lineTo(x,y+r);ctx.quadraticCurveTo(x,y,x+r,y);ctx.fill();
        }}}}
    const cx=sizePx/2,cy=sizePx/2,ms=sizePx*CONFIG.motif.sizeRatio,mdr=ms*CONFIG.motif.dotRadiusRatio,cr=ms/2+mdr*3;
    ctx.fillStyle=C.bg; ctx.beginPath(); ctx.arc(cx,cy,cr,0,Math.PI*2); ctx.fill();
    drawRingCheck(ctx,cx,cy,ms,mdr);
}

const canvases = {};
const SIZE_LABELS = {400:'XL — Print',280:'Large — Sticker',180:'Medium — Card',120:'Small — UI'};

function renderAll() {
    const row = document.getElementById('qrRow');
    row.innerHTML = '';
    row.style.background = C.bg;
    row.style.boxShadow = '0 4px 24px rgba(0,0,0,0.15)';
    const qr = generateQR(CONFIG.urls[currentUrlIndex]);
    let num = 1;
    CONFIG.sizes.forEach((px, si) => {
        const cell = document.createElement('div');
        cell.className = 'qr-cell';
        const c = document.createElement('canvas');
        c.style.width = px+'px'; c.style.height = px+'px';
        drawQR(c, qr, px*2);
        cell.appendChild(c);
        canvases[si] = c;
        if(px>=120){const w=document.createElement('div');w.className='dot-text-wrap';w.appendChild(renderDotTextCanvas(CONFIG.text.brandName,Math.max(1.5,px*0.008),C.module));cell.appendChild(w);}
        if(px>=120){const tw=document.createElement('div');tw.className='dot-text-wrap';tw.appendChild(renderDotTextCanvas(CONFIG.text.tagline,Math.max(1,px*0.0051),C.tagline));cell.appendChild(tw);}
        const m = document.createElement('div');
        m.className = 'asset-meta';
        m.innerHTML = `<div class="meta-label" style="color:#fff">#${num} — ${SIZE_LABELS[px]||px+'px'}</div><div class="meta-px">${px}px</div><div class="download-row"><button class="dl-btn" style="border-color:${C.module};color:${C.module}" onclick="dlPNG(${si})">PNG</button><button class="dl-btn" style="border-color:${C.module};color:${C.module}" onclick="dlSVG(${si})">SVG</button></div>`;
        cell.appendChild(m);
        row.appendChild(cell);
        num++;
    });

    // URL buttons
    const urlBtns = document.getElementById('urlButtons');
    urlBtns.innerHTML = '';
    CONFIG.urls.forEach((u, i) => {
        const b = document.createElement('button');
        b.className = 'url-btn' + (i===currentUrlIndex?' active':'');
        b.textContent = i===0?'Homepage':'Sample Item';
        b.onclick = () => { currentUrlIndex=i; renderAll(); };
        urlBtns.appendChild(b);
    });
    document.getElementById('currentUrlDisplay').textContent = CONFIG.urls[currentUrlIndex];

    // Config display
    document.getElementById('configDisplay').textContent = JSON.stringify(CONFIG, null, 2);
}

function dlPNG(si) {
    const c=canvases[si]; c.toBlob(b=>{const a=document.createElement('a');a.href=URL.createObjectURL(b);a.download=`foundthat-qr-${CONFIG.variant}-${CONFIG.sizes[si]}px.png`;a.click();},'image/png');
}
function dlSVG(si) {
    const c=canvases[si],du=c.toDataURL('image/png'),w=c.width/2,h=c.height/2;
    let svg=`<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" viewBox="0 0 ${w} ${h}" width="${w}" height="${h}"><image width="${w}" height="${h}" xlink:href="${du}"/></svg>`;
    const a=document.createElement('a');a.href=URL.createObjectURL(new Blob([svg],{type:'image/svg+xml'}));a.download=`foundthat-qr-${CONFIG.variant}-${CONFIG.sizes[si]}px.svg`;a.click();
}
function copyConfig() {
    const text=JSON.stringify(CONFIG,null,2);
    const ta=document.createElement('textarea');ta.value=text;document.body.appendChild(ta);ta.select();document.execCommand('copy');document.body.removeChild(ta);
    alert('Config JSON copied to clipboard');
}

renderAll();
''' + '''
</script>
</body>
</html>'''

with open(html_path, 'w') as f:
    f.write(html)

print(f"Generated: {html_path}")
print(f"  Variant: {config['variant']}")
print(f"  Version: {config['version']}")
print(f"  Sizes:   {config['sizes']}")
