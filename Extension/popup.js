'use strict';
const $=s=>document.querySelector(s), list=$('main'), statusLine=$('footer');
let accounts=[];
async function call(msg){
 try{
  const result=await chrome.runtime.sendNativeMessage("local.accountdock.launcher",msg);
  if(!result.ok)throw Error();
  if(msg.op==='list'){accounts=result.items;render()}else window.close();
 }catch{statusLine.textContent='操作失败，请检查本机账号中心是否已安装，然后重新打开扩展。'}
}
function render(){
 list.replaceChildren();
 const q=$('#query').value.trim().toLowerCase();
 for(const a of accounts.filter(a=>[a.name,a.email,a.group,a.sites].join(' ').toLowerCase().includes(q))){
  const row=document.createElement('button');
  const add=(p,t,v)=>{let n=document.createElement(t);n.textContent=v;p.append(n);return n};
  add(row,'i',Array.from(a.name||'G')[0].toUpperCase());
  const info=add(row,'span','');add(info,'b',(a.fav?'★ ':'')+a.name);
  add(info,'small',[a.email,a.group].filter(Boolean).join(' · ')||'本地配置');
  if(a.sites){const line=add(info,'small',a.sites);line.title=a.sites;line.style.color='#245ac7';}
  add(row,'em','打开 ↗');
  row.onclick=()=>call({op:'open',id:a.id,service:$('#service').selectedIndex});
  list.append(row);
 }
 statusLine.textContent=list.childElementCount?'选择服务后点击账号，在对应的独立窗口打开。':accounts.length?'没有匹配项。':'点击管理账号，创建第一个独立配置。';
}
$('#edit').onclick=()=>call({op:'manage'});
$('#query').oninput=render;
call({op:'list'});
