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
