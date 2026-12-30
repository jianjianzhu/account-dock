'use strict';
const $=s=>document.querySelector(s), list=$('main'), statusLine=$('footer');
let accounts=[],filter="all";
const theme=localStorage.getItem("accountdock-dark");
document.body.classList.toggle("dark",theme===null?matchMedia("(prefers-color-scheme: dark)").matches:theme==="1");
$('#theme').onclick=()=>localStorage.setItem("accountdock-dark",document.body.classList.toggle("dark")?"1":"0");
const risk=a=>["需要验证","异常","停用"].includes(a.state);
for(const [id,title,match] of [["all","全部",()=>true],["due","即将到期",a=>a.soon],["risk","需关注",risk]]){
 const b=$('#'+id);
 b.onclick=()=>{filter=id;render()};
 b.update=()=>{b.textContent=title+" "+accounts.filter(match).length;b.setAttribute('aria-pressed',String(filter===id))};
}
async function call(msg){
 try{
  const result=await chrome.runtime.sendNativeMessage("local.accountdock.launcher",msg);
  if(!result.ok)throw Error();
  if(msg.op==='list'){accounts=result.items;render()}else window.close();
 }catch{statusLine.textContent='操作失败，请检查本机账号中心是否已安装，然后重新打开扩展。'}
}
function render(){
 list.replaceChildren();
 for(const id of ['all','risk','due'])$('#'+id).update();
 const q=$('#query').value.trim().toLowerCase();
 for(const a of accounts.filter(a=>(filter==="all"||(filter==="due"?a.soon:risk(a)))&&[a.name,a.email,a.group,a.sites,a.tags,a.state,a.plans].join(' ').toLowerCase().includes(q))){
  const row=document.createElement('button');
  const add=(p,t,v)=>{let n=document.createElement(t);n.textContent=v;p.append(n);return n};
  add(row,'i',Array.from(a.name||'G')[0].toUpperCase());
  const info=add(row,'span','');add(info,'b',(a.fav?'★ ':'')+a.name);
  add(info,'small',[a.email,a.group].filter(Boolean).join(' · ')||'本地配置');
  add(info,'small',[a.state,a.tags,'安全 '+(a.score||0)+'/6'].filter(Boolean).join(' · '));
  if(a.plans){const label=add(info,'small',a.plans);label.title=a.plans;if(a.soon)label.className='warning';}
  if(a.sites){const line=add(info,'small',a.sites);line.title=a.sites;line.className='sites';}
  add(row,'em','打开 ↗');
  row.onclick=()=>call({op:'open',id:a.id,service:$('#service').selectedIndex});
  const group=document.createElement('div');
  group.className='actions';
  group.append(row);
  const tools=add(group,'aside','');
  const copy=add(tools,'button','复制邮箱');
  copy.disabled=!a.email;
  copy.onclick=async()=>{try{await navigator.clipboard.writeText(a.email);statusLine.textContent='邮箱已复制'}catch{statusLine.textContent='无法复制，请在桌面版点击邮箱地址'}};
  const vault=add(tools,'button','2FA / 辅助');
  vault.title='打开本机验证器，查看密钥、动态码与辅助邮箱';
  vault.onclick=()=>call({op:'vault',id:a.id});
  list.append(group);
 }
 statusLine.textContent=list.childElementCount?'选择服务后点击账号，在对应的独立窗口打开。':accounts.length?'没有匹配项。':'点击管理账号，创建第一个独立配置。';
}
$('#edit').onclick=()=>call({op:'manage'});
$('#query').oninput=render;
call({op:'list'});
