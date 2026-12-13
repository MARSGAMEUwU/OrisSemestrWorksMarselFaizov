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
