'use strict';
let cardId=Number(new URLSearchParams(location.search).get('id'))||null,version=null,categories=[],dirty=false,ready=false,previewMode=false,imageUrl=null,objectUrl=null;
const fields=['name','slug','copies','category','kind','attack-range','base-health','victory-condition','revealed','health-bonus'];
const content={description:'<h2>Full Description</h2><p></p>',effects:'<h2>Effects</h2><p></p>'};
const code=()=>categories.find(c=>c.Id===Number($('category').value))?.Code;
function dependentFields(){
  const category=code();
  const visibility={'kind-field':category==='blue','range-field':category==='blue'&&$('kind').value==='weapon','health-field':category==='character','victory-field':category==='role','revealed-field':category==='role','bonus-field':category==='role'};
  Object.entries(visibility).forEach(([id,visible])=>{$(id).hidden=!visible;$(id).querySelectorAll('input,select').forEach(input=>input.disabled=!visible);});
  $('attack-range').required=visibility['range-field'];$('base-health').required=visibility['health-field'];$('victory-condition').required=visibility['victory-field'];$('health-bonus').required=visibility['bonus-field'];
  if(category!=='blue'||$('kind').value!=='weapon')$('attack-range').value='1';
  renderCard();
}
function renderCard(){
  $('preview-name').textContent=$('name').value||'Название';$('preview-attributes').replaceChildren();
  const add=(label,value)=>{const div=document.createElement('div'),dt=document.createElement('dt'),dd=document.createElement('dd');dt.textContent=label;dd.textContent=String(value);div.append(dt,dd);$('preview-attributes').append(div);};
  add('Категория',categories.find(c=>c.Id===Number($('category').value))?.Name||'—');
  if(code()==='blue'){add('Тип',$('kind').value==='weapon'?'Оружие':'Снаряжение');if($('kind').value==='weapon')add('Дальность',$('attack-range').value);}
  if(code()==='character')add('Здоровье',$('base-health').value);
  if(code()==='role'){add('Условие победы',$('victory-condition').value);add('Открыта в начале',$('revealed').checked?'Да':'Нет');add('Бонус здоровья',$('health-bonus').value);}
  add('Экземпляров',$('copies').value);
}
function markDirty(){if(ready)dirty=true;}
fields.forEach(id=>$(id).addEventListener('input',()=>{markDirty();if(id==='category'||id==='kind')dependentFields();else renderCard();}));
$('image').addEventListener('change',()=>{
  const file=$('image').files[0];if(objectUrl)URL.revokeObjectURL(objectUrl);objectUrl=null;
  if(file&&(!['image/jpeg','image/png','image/webp'].includes(file.type)||file.size>2097152)){status('Нужен JPEG, PNG или WebP до 2 МБ.',true);$('image').value='';$('preview-image').src=imageUrl||'../assets/card-placeholder.svg';return;}
  if(file)objectUrl=URL.createObjectURL(file);
  $('preview-image').src=objectUrl||imageUrl||'../assets/card-placeholder.svg';markDirty();
});
function populate(card){
  cardId=card.Id;version=card.Version;$('name').value=card.Name;$('slug').value=card.Slug;$('slug').disabled=true;$('copies').value=card.Copies;$('category').value=card.CategoryId;
  $('kind').value=card.Details.Kind||'weapon';dependentFields();
  $('attack-range').value=card.Details.AttackRange||1;$('base-health').value=card.Details.BaseHealth||4;$('victory-condition').value=card.Details.VictoryCondition||'';$('revealed').checked=!!card.Details.RevealedAtStart;$('health-bonus').value=card.Details.StartingHealthBonus||0;
  content.description=card.FullDescriptionHtml;content.effects=card.EffectsHtml;
  imageUrl=card.Image?.Url||null;$('image').value='';if(objectUrl){URL.revokeObjectURL(objectUrl);objectUrl=null;}$('preview-image').src=imageUrl||'../assets/card-placeholder.svg';
  for(const area of ['description','effects']){const editor=tinymce.get(area+'-editor');if(editor){editor.setContent(content[area]);editor.undoManager.clear();editor.undoManager.add();}}
  $('save').textContent='Сохранить изменения';$('page-title').textContent='Редактирование карты';$('public-link').href=card.ViewUrl;$('public-link').hidden=false;renderCard();dirty=false;
  if(card.Warnings?.length)status('Не все файлы страницы найдены. Проверьте содержимое перед сохранением.',true);
}
(async()=>{
  try{
    if (!await requireEditor()) return;
    categories=await api('/card/categories');categories.forEach(category=>{const option=document.createElement('option');option.value=category.Id;option.textContent=category.Name;$('category').append(option);});dependentFields();
    if(cardId)populate((await api('/card/get?id='+cardId)).Card);
    if(!window.tinymce)throw new Error('Не загрузились локальные файлы TinyMCE.');
    for(const area of ['description','effects'])$(area+'-editor').innerHTML=content[area];
    await Promise.all(['description','effects'].map(area=>tinymce.init({target:$(area+'-editor'),inline:true,license_key:'gpl',base_url:'vendor/tinymce',suffix:'.min',skin:'oxide-dark',language:'ru',language_url:'vendor/tinymce/langs/ru.js',promotion:false,branding:false,fixed_toolbar_container:'#toolbar',toolbar_mode:'wrap',menubar:'edit insert format tools',plugins:'advlist autolink lists link charmap emoticons searchreplace code',toolbar:'undo redo | blocks | bold italic underline strikethrough | bullist numlist | link unlink emoticons charmap | removeformat searchreplace code',block_formats:'Paragraph=p;Heading 2=h2;Heading 3=h3;Heading 4=h4',paste_data_images:false,invalid_elements:'img,table,iframe,script,style,svg,object,embed',valid_styles:{'*':''},emoticons_database_url:'vendor/tinymce/plugins/emoticons/js/emojis.min.js',convert_urls:false,setup:editor=>{editor.on('input change Undo Redo',markDirty);editor.on('focus',()=>{$('toolbar-status').textContent='Редактируется: '+(area==='description'?'Full Description':'Effects');});}})));
    ready=true;$('save').disabled=false;$('preview-toggle').disabled=false;dirty=false;tinymce.get('description-editor').focus();
  }catch(error){status(describe(error),true);$('toolbar-status').textContent='Редактор не готов.';}
})();
$('preview-toggle').addEventListener('click',()=>{previewMode=!previewMode;document.body.classList.toggle('readonly',previewMode);$('meta-form').hidden=previewMode;$('toolbar').hidden=previewMode;['description','effects'].forEach(area=>tinymce.get(area+'-editor').mode.set(previewMode?'readonly':'design'));$('preview-toggle').textContent=previewMode?'Редактировать':'Предпросмотр';});
$('save').addEventListener('click',async()=>{
  if(!ready||!$('meta-form').reportValidity())return;
  const name=$('name').value.trim();if(!name){status('Укажите название.',true);return;}
  if(!confirm((cardId?'Сохранить изменения страницы «':'Создать страницу «')+name+'»?'))return;
  const category=code();let details={};
  if(category==='blue')details={kind:$('kind').value,attackRange:$('kind').value==='weapon'?Number($('attack-range').value):null};
  if(category==='character')details={baseHealth:Number($('base-health').value)};
  if(category==='role')details={victoryCondition:$('victory-condition').value,revealedAtStart:$('revealed').checked,startingHealthBonus:Number($('health-bonus').value)};
  const payload={name,slug:$('slug').value,categoryId:Number($('category').value),copies:Number($('copies').value),details,fullDescriptionHtml:tinymce.get('description-editor').getContent(),effectsHtml:tinymce.get('effects-editor').getContent(),...(cardId?{version}: {})};
  $('save').disabled=true;status('Сохраняем страницу…');
  try{
    const request={payload};
    if(cardId)request.id=Number(cardId);
    const file=$('image').files[0];
    if(file){
      if(file.size>2*1024*1024)throw new Error('Изображение должно быть не больше 2 МБ.');
      request.imageBase64=await new Promise((resolve,reject)=>{
        const reader=new FileReader();
        reader.onload=()=>resolve(reader.result.slice(reader.result.indexOf(',')+1));
        reader.onerror=()=>reject(new Error('Не удалось прочитать изображение.'));
        reader.readAsDataURL(file);
      });
    }
    const result=await api(cardId?'/card/update':'/card/create',request,true);populate(result.Card);history.replaceState(null,'','editor.html?id='+cardId);status('Страница сохранена.');}
  catch(error){status(describe(error),true);if(error.data?.Code==='version_conflict'&&confirm('Другой редактор уже изменил эту карту. Загрузить актуальную версию? Ваши несохранённые изменения будут потеряны.')){try{populate((await api('/card/get?id='+cardId)).Card);status('Загружена актуальная версия.');}catch(reloadError){status(describe(reloadError),true);}}}
  finally{$('save').disabled=false;}
});
window.addEventListener('beforeunload',event=>{if(dirty){event.preventDefault();event.returnValue='';}});
