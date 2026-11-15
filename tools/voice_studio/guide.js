'use strict';
(() => {
  const $ = id => document.getElementById(id);
  const synth = window.speechSynthesis;
  const shots = window.GhostLabShots;
  const minute = n => `${Math.floor(Math.max(0,n)/60).toString().padStart(2,'0')}:${Math.floor(Math.max(0,n)%60).toString().padStart(2,'0')}`;
  let saved = {};
  try { saved = JSON.parse(localStorage.getItem('ghostlab-shot-guide-v1') || '{}'); } catch (_) {}
  let clock, voices = [], wake, utterance, speechToken = 0, voiceName = saved.voice || '', hasStarted = false;
  const ko = () => $('language').value === 'ko-KR';
  const text = (k,e) => ko() ? k : e;
  const shot = () => shots.find(s => s.id === Number($('scene').value));
  const active = () => clock && ['running','paused'].includes(clock.state);
  const sayNotice = value => { $('notice').textContent = value; };
  function saveSettings() {
    try { localStorage.setItem('ghostlab-shot-guide-v1', JSON.stringify({scene:$('scene').value,language:$('language').value,lead:$('lead').value,pace:$('pace').value,voice:voiceName,volume:$('volume').value})); } catch (_) {}
  }
  function buildCues() {
    const lead = Number($('lead').value), pace = Number($('pace').value);
    const cues = [{at:0,kind:'prepare',title:'Get Quest ready',ko:'준비 시간입니다. 퀘스트 영상 녹화를 켜고, 시작 화면으로 돌아오세요. 마이크는 꺼둡니다.',en:'Preparation time. Start Quest video recording and return to your starting view. Keep the Quest microphone off.'}];
    cues.push({at:lead-4,kind:'count',title:'Get ready',ko:'셋, 둘, 하나.',en:'Three, two, one.'});
    shot().cues.forEach((cue,index) => cues.push({...cue,at:lead+cue.at*pace,kind:index===shot().cues.length-1?'finish':'action',number:index+1}));
    return cues;
  }
  function resetView() {
    cancelSpeech(); releaseScreen(); hasStarted=false;
    clock = new ShotClock(buildCues());
    $('scene-summary').textContent = shot().edit;
    $('cue-title').textContent = 'Prepare your shot';
    $('cue-text').textContent = shot().prep[ko()?'ko':'en'];
    $('cue-kicker').textContent = 'BEFORE YOU START';
    $('step').textContent = `SCENE ${String(shot().id).padStart(2,'0')}`;
    sayNotice(''); renderPlan(); render();
  }
  function renderPlan() {
    const list = $('cue-list'); list.replaceChildren();
    const actionStart = clock.cues.find(c=>c.number===1).at;
    clock.cues.forEach((cue,index) => {
      if (!cue.number) return;
      const item=document.createElement('li'); item.dataset.cueIndex=index;
      const time=document.createElement('time'); time.textContent=minute(cue.at-actionStart);
      const detail=document.createElement('div'), title=document.createElement('strong'), line=document.createElement('p');
      title.textContent=cue.title; line.textContent=cue[ko()?'ko':'en']; detail.append(title,line); item.append(time,detail); list.append(item);
    });
    $('plan-time').textContent = `${minute(clock.cues.at(-1).at-actionStart)} + preparation`;
  }
  function render() {
    const running=clock.state==='running', paused=clock.state==='paused', busy=running||paused;
    document.body.classList.toggle('running',busy);
    $('phase').textContent = paused?'PAUSED':clock.state==='done'?'TAKE COMPLETE':running?(!clock.cues[clock.current]?.number?'PREPARING':'GUIDING'):'READY';
    $('clock').textContent=minute(clock.elapsed); $('duration').textContent='/ '+minute(clock.cues.at(-1).at);
    $('progress').value=100*Math.min(1,clock.elapsed/Math.max(1,clock.cues.at(-1).at));
    $('start').hidden=busy; $('start').textContent=hasStarted?'▶ Start again':'▶ Start guide';
    $('pause').hidden=!busy; $('pause').textContent=paused?'▶ Resume':'Ⅱ Pause';
    $('delay').disabled=!busy; $('repeat').disabled=clock.current<0 || !hasStarted;
    $('previous').disabled=!busy||clock.current<=0; $('next').disabled=!busy||clock.next>=clock.cues.length;
    $('restart').disabled=!hasStarted; $('stop').disabled=!busy;
    ['scene','language','lead','pace','voice','test'].forEach(id=>$(id).disabled=busy);
    const next=clock.cues[clock.next];
    $('next-time').textContent=busy&&next?`${Math.max(0,Math.ceil(next.at-clock.elapsed))}s`:'—';
    $('next-text').textContent=busy&&next?next.title:clock.state==='done'?text('퀘스트 녹화를 종료하세요.','Stop the Quest recording.'):text('준비되면 Start guide를 누르세요.','Start when you are ready.');
    $('next-label').textContent=paused?'Schedule paused':'Next cue';
    for(const li of $('cue-list').children)li.classList.toggle('current',Number(li.dataset.cueIndex)===clock.current);
  }
  function populateVoices() {
    const before=$('voice').value;
    voices=synth?synth.getVoices():[];
    const language=$('language').value.split('-')[0];
    const matches=voices.filter(v=>v.lang.toLowerCase().startsWith(language)).sort((a,b)=>Number(b.localService)-Number(a.localService));
    $('voice').replaceChildren();
    for (const v of matches) { const option=document.createElement('option'); option.value=v.voiceURI; option.textContent=v.name; $('voice').append(option); }
    if (!matches.length) { const option=document.createElement('option'); option.value='';option.textContent=voices.length?'No matching voice':'System default';$('voice').append(option); }
    if(matches.some(v=>v.voiceURI===before))$('voice').value=before;
    else if(matches.some(v=>v.voiceURI===voiceName))$('voice').value=voiceName;
    voiceName=$('voice').value;
    const chosen=matches.find(v=>v.voiceURI===voiceName);
    $('voice-status').textContent=!synth?'Speech unavailable. Use Android Chrome.':!matches.length&&voices.length?text('한국어 음성이 없습니다. English를 선택하거나 휴대폰에서 열어주세요.','No matching voice. Choose another language.'):chosen?.localService?'Device voice · no API key':chosen?'System voice · may use network':'Voices are loading. Tap Test voice.';
  }
  function cancelSpeech() { speechToken++; if(synth)synth.cancel(); utterance=null; }
  function speak(value, finished) {
    cancelSpeech();
    if(!synth){failure(text('이 브라우저는 음성 안내를 지원하지 않습니다.','This browser does not support speech.'));return;}
    if(voices.length&&!voices.some(v=>v.lang.toLowerCase().startsWith($('language').value.split('-')[0]))){failure(text('한국어 음성이 없습니다. 휴대폰에서 열거나 English를 선택하세요.','A voice for this language is unavailable.'));return;}
    const token=speechToken;
    const u=new SpeechSynthesisUtterance(value); utterance=u;
    const v=voices.find(x=>x.voiceURI===$('voice').value); if(v)u.voice=v;
    u.lang=$('language').value;u.rate=1;u.volume=Number($('volume').value);
    let began=false;
    u.onstart=()=>{if(token===speechToken)began=true;};
    u.onend=()=>{if(token!==speechToken)return;utterance=null;if(finished)finished();};
    u.onerror=e=>{if(token!==speechToken||['canceled','interrupted'].includes(e.error))return;failure(text('음성을 재생하지 못했습니다. Test voice로 소리를 확인한 뒤 다시 시작하세요.','Speech failed. Check Test voice, then start again.')+` (${e.error})`);};
    synth.speak(u);
    setTimeout(()=>{if(token===speechToken&&!began&&utterance===u)failure(text('음성이 시작되지 않아 일시정지했습니다. 브라우저와 미디어 음량을 확인하세요.','Speech did not start. Check the browser and media volume.'));},5000);
  }
  function failure(message) { if(clock?.state==='running')clock.pause();cancelSpeech();releaseScreen();sayNotice(message);render(); }
  async function holdScreen() {
    if(!navigator.wakeLock){$('screen-status').textContent='Keep screen on manually';return;}
    try {
      if(wake&&!wake.released)return;
      const lock=await navigator.wakeLock.request('screen');
      if(!active()){await lock.release();return;}
      wake=lock; $('screen-status').textContent='Screen kept awake';
      lock.addEventListener('release',()=>{if(wake===lock){wake=null;$('screen-status').textContent='Keep screen on manually';}});
    } catch (_) { $('screen-status').textContent='Keep screen on manually'; }
  }
  function releaseScreen(){if(wake){const old=wake;wake=null;old.release().catch(()=>{});} $('screen-status').textContent='Screen lock on start';}
  function showCue(cue) {
    $('cue-title').textContent=cue.title; $('cue-text').textContent=cue[ko()?'ko':'en'];
    $('cue-kicker').textContent=cue.kind==='prepare'?'START QUEST RECORDING':cue.kind==='count'?'READY IN':`CUE ${cue.number} / ${shot().cues.length}`;
    if(cue.kind==='count'&&navigator.vibrate)navigator.vibrate(35);
    speak(cue[ko()?'ko':'en'],cue.kind==='finish'?releaseScreen:undefined);
  }
  function tick(){
    if(!clock)return;
    // A slow system voice may outlast its slot. Shift future cues, never truncate
    // the instruction or modify the current cue after the clock has completed it.
    if(clock.state==='running'&&utterance&&clock.cues[clock.next]?.at<=clock.elapsed){
      clock.delay(2);renderPlan();render();return;
    }
    const cue=clock.tick();
    if(cue?.interrupted){cancelSpeech();releaseScreen();sayNotice(text('타이머가 중단되어 일시정지했습니다. Resume을 누르면 다음 안내부터 이어집니다.','The timer was interrupted. Resume continues from the next cue.'));}
    else if(cue)showCue(cue);
    render();
  }
  function begin(){resetView();hasStarted=true;clock.start();holdScreen();saveSettings();tick();$('cue-title').scrollIntoView({block:'center',behavior:'smooth'});}
  $('start').addEventListener('click',begin);$('restart').addEventListener('click',begin);
  $('pause').addEventListener('click',()=>{
    if(clock.state==='running'){clock.pause();cancelSpeech();releaseScreen();sayNotice(text('일시정지했습니다. Repeat cue로 현재 안내를 다시 들을 수 있습니다.','Paused. Repeat cue restarts the current step.'));}
    else{clock.resume();holdScreen();sayNotice('');tick();}
    render();
  });
  $('stop').addEventListener('click',()=>{clock.stop();cancelSpeech();releaseScreen();sayNotice(text('가이드를 멈췄습니다. 퀘스트 녹화는 직접 종료하세요.','Guide stopped. Stop Quest recording separately.'));render();});
  $('delay').addEventListener('click',()=>{clock.delay(10);sayNotice(text('다음 안내부터 10초 늦췄습니다.','Added ten seconds before the next cue.'));renderPlan();render();});
  function move(index){cancelSpeech();const cue=clock.seek(index);if(cue)showCue(cue);sayNotice('');if(active())holdScreen();render();}
  $('repeat').addEventListener('click',()=>move(clock.current));
  $('previous').addEventListener('click',()=>move(Math.max(0,clock.current-1)));
  $('next').addEventListener('click',()=>move(clock.next));
  $('test').addEventListener('click',()=>{populateVoices();sayNotice('');speak(text('고스트랩 촬영 안내입니다. 이 목소리가 들리면 준비가 끝났습니다.','This is the GhostLab shot guide. If you can hear this voice, you are ready.'),()=>{$('voice-status').textContent=text('음성 테스트 재생 완료','Voice test finished');});});
  shots.forEach(s=>{const option=document.createElement('option');option.value=s.id;option.textContent=`${String(s.id).padStart(2,'0')} · ${s.title}`;$('scene').append(option);});
  $('scene').value=shots.some(s=>s.id===Number(saved.scene))?saved.scene:'4';
  for(const id of ['language','lead','pace'])if([...$(id).options].some(o=>o.value===String(saved[id])))$(id).value=saved[id];
  if(Number(saved.volume)>=.1&&Number(saved.volume)<=1)$('volume').value=saved.volume;
  for(const id of ['scene','language','lead','pace'])$(id).addEventListener('change',()=>{if(id==='language')populateVoices();resetView();saveSettings();});
  $('voice').addEventListener('change',()=>{voiceName=$('voice').value;saveSettings();});
  $('volume').addEventListener('input',saveSettings);
  if(synth)synth.addEventListener('voiceschanged',populateVoices);
  document.addEventListener('visibilitychange',()=>{if(document.hidden&&clock.state==='running'){clock.pause();cancelSpeech();releaseScreen();sayNotice(text('휴대폰 화면이 숨겨져 일시정지했습니다. 페이지를 켜둔 채 Resume을 누르세요.','Phone page hidden; the guide is paused. Keep this page visible and select Resume.'));render();}});
  window.addEventListener('pagehide',()=>{clock.stop();cancelSpeech();releaseScreen();});
  populateVoices();resetView();setInterval(tick,100);
})();
