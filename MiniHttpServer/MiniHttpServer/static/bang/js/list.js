'use strict';
const base = location.pathname.slice(0,location.pathname.toLowerCase().indexOf('/admin'));
const $ = id => document.getElementById(id);
async function api(route,fields,asJson=false) {
  const options={credentials:'same-origin',cache:'no-store'};
  if(fields!==undefined){
    options.method='POST';
    options.body = new URLSearchParams(asJson ? {...fields, payload: JSON.stringify(fields.payload)} : fields);
    
  }
  const response=await fetch(base+route,options);
  const body=await response.text();let data;try{data=JSON.parse(body);}catch{data={Message:response.status===403?'Недостаточно прав.':response.status===401?'Необходимо войти.':'Ошибка сервера.',Code:'http_error'};}
  if(!response.ok){const error=new Error(data.Message||'Ошибка запроса.');error.status=response.status;error.data=data;throw error;}
  return data;
}
function status(message,error=false){const el=$('status');if(el){el.textContent=message;el.classList.toggle('error',error);}}
function describe(error){const fields=error.data?.Errors;return error.message+(fields?.length?'\n'+fields.map(x=>x.Field+': '+x.Message).join('\n'):'');}
function go(page){location.href=base+'/admin/'+page;}
async function requireUser(){try{const result=await api('/account/me');return result.User;}catch(error){if(error.status===401){go('login.html');return null;}throw error;}}
async function requireEditor() {
  const user = await requireUser();
  if (user && !user.EditorMod) status('Нет доступа к редактору.', true);
  return user?.EditorMod ? user : null;
}
document.querySelectorAll('[data-home]').forEach(a=>a.href=base+'/');

;
'use strict';
async function load(){
  status('Загружаем карты…');$('cards').replaceChildren();
  try{
    const cards=await api('/card/list');
    if(!cards.length){status('Карт пока нет.');return;}
    cards.forEach(card=>{
      const li=document.createElement('li'),name=document.createElement('strong');name.textContent=card.Name;li.append(name);
      const link=document.createElement('a');link.href='editor.html?id='+card.Id;link.className='button';link.textContent='Редактировать';li.append(link);
      const button=document.createElement('button');button.textContent='Удалить';button.className='danger';button.addEventListener('click',async()=>{
        if(!confirm('Удалить страницу «'+card.Name+'»? Это удалит её данные и файлы.'))return;
        button.disabled=true;try{await api('/card/delete',{id:card.Id});await load();}catch(error){status(describe(error),true);button.disabled=false;}
      });li.append(button);
      $('cards').append(li);
    });status('Карт: '+cards.length);
  }catch(error){status(describe(error),true);}
}
(async()=>{try{const user=await requireEditor();if(!user){$('refresh').hidden=true;return;}$('user').textContent=user.Nickname;
  $('create').hidden=false;await load();
}catch(error){status(describe(error),true);}})();
$('refresh').addEventListener('click',load);
$('logout').addEventListener('click',async()=>{try{await api('/account/logout',{});go('login.html');}catch(error){status(describe(error),true);}});
