'use strict';

const $ = id => document.getElementById(id);
let session, sceneIndex = 0, phase = 'idle';
let stream, context, capture, input, silence;
let chunks = [], activeTake, pendingTake, startedAt = 0, countdownTimer, stopTimer;
let objectUrls = [], fontSize = 38, currentPhrase = -1;
let ending = false, openingMic = false, closingMic = false;
let wakeLock;

const scene = () => session.scenes[sceneIndex];
const locked = () => phase !== 'idle';
const minute = seconds => `${Math.floor(seconds / 60).toString().padStart(2, '0')}:${Math.floor(seconds % 60).toString().padStart(2, '0')}`;
const words = text => text.trim().split(/\s+/).filter(Boolean).length;

function message(text, error = false) {
  $('message').replaceChildren(document.createTextNode(text));
  $('message').classList.toggle('error', error);
}

async function api(path, options = {}) {
  const response = await fetch(path, {...options, headers: {
    'X-Voice-Studio-Token': session?.token || '',
    ...(options.body && typeof options.body === 'string' ? {'Content-Type': 'application/json'} : {}),
    ...options.headers
  }});
  const result = await response.json();
  if (!response.ok) throw new Error(result.error || 'The local studio could not complete this action.');
  return result;
}

async function refresh() {
  session = await api('/api/session');
  renderNavigation();
  renderTakes();
  renderStorage();
  updateControls();
}

function renderStorage() {
  $('storage').textContent = `Saved in ${session.storagePath}`;
  $('folder').hidden = $('close').hidden = !!session.phoneClient;
  $('storage-label').textContent = session.phoneClient ? 'Saved on recording PC' : 'Saved on this PC';
}

async function holdScreen() {
  if (navigator.wakeLock && document.visibilityState === 'visible') {
    try {
      const candidate = await navigator.wakeLock.request('screen');
      if (['preparing','countdown','recording'].includes(phase)) wakeLock = candidate;
      else await candidate.release();
    } catch { /* Keep recording if the OS declines. */ }
  }
}

function releaseScreen() {
  wakeLock?.release().catch(() => {}); wakeLock = null;
}

function renderNavigation() {
  const count = Object.keys(session.selected).length;
  $('completion').textContent = `${count} of ${session.scenes.length} scenes selected`;
  $('progress').value = count;
  $('export').textContent = `Export selected · ${count} / ${session.scenes.length}`;
  $('scenes').replaceChildren();
  session.scenes.forEach((s, i) => {
    const button = document.createElement('button');
    button.className = 'scene-button' + (i === sceneIndex ? ' active' : '');
    button.dataset.scene = s.id;
    button.setAttribute('aria-current', i === sceneIndex ? 'step' : 'false');
    for (const [className, text] of [['num', String(i + 1).padStart(2, '0')], ['name', s.title], ['done', session.selected[s.id] ? '✓' : '']]) {
      const span = document.createElement('span'); span.className = className; span.textContent = text;
      button.append(span);
    }
    button.onclick = () => chooseScene(i);
    button.disabled = locked();
    $('scenes').append(button);
  });
}

function renderScript() {
  $('script').replaceChildren();
  const phrases = scene().text.trim().match(/\S+(?:\s+\S+){0,5}/g) || [];
  let precedingWords = 0;
  for (const text of phrases) {
    const span = document.createElement('span');
    span.className = 'phrase'; span.textContent = text;
    span.dataset.start = precedingWords;
    precedingWords += words(text);
    span.dataset.end = precedingWords;
    $('script').append(span, document.createTextNode(' '));
  }
  $('word-count').textContent = `${words(scene().text)} words`;
  $('prompter').scrollTop = 0;
  currentPhrase = -1;
}

function chooseScene(index) {
  if (locked() || !session || index < 0 || index >= session.scenes.length) return;
  document.querySelectorAll('audio').forEach(audio => audio.pause());
  sceneIndex = index;
  localStorage.setItem('voice-scene', String(index));
  $('scene-number').textContent = `SCENE ${String(index+1).padStart(2,'0')} / ${String(session.scenes.length).padStart(2,'0')}`;
  $('scene-title').textContent = scene().title;
  $('target').textContent = `~${scene().targetSeconds}s`;
  $('edit-time').textContent = `${scene().editTime} in the film`;
  $('direction').textContent = scene().direction;
  $('clock').replaceChildren(document.createTextNode('00:00'), Object.assign(document.createElement('span'), {textContent: '.0'}));
  renderScript(); renderNavigation(); renderTakes(); updateControls();
}

function renderTakes() {
  $('takes').replaceChildren();
  const list = session.takes.filter(take => take.sceneId === scene().id);
  $('take-count').textContent = list.length;
  if (!list.length) {
    const empty = document.createElement('div'); empty.className = 'empty-takes';
    empty.textContent = 'Your recordings will appear here. Retakes keep the earlier audio.';
    $('takes').append(empty); return;
  }
  list.forEach((take, index) => {
    const chosen = session.selected[take.sceneId] === take.id;
    const card = document.createElement('article'); card.className = 'take' + (chosen ? ' chosen' : '');
    card.dataset.takeId = take.id;
    const info = document.createElement('div'); info.className = 'take-info';
    const title = document.createElement('strong'); title.textContent = `Take ${list.length-index}`;
    const details = document.createElement('span');
    details.textContent = `${take.seconds.toFixed(1)}s · ${new Date(take.createdUtc).toLocaleTimeString([], {hour:'2-digit', minute:'2-digit'})} · WAV`;
    const download = document.createElement('a'); download.href = `/api/audio/${take.id}.wav`;
    download.download = take.filename; download.textContent = 'Download'; download.className = 'take-download';
    info.append(title, details, download);
    const audio = document.createElement('audio'); audio.controls = true; audio.preload = 'metadata';
    audio.src = `/api/audio/${take.id}.wav`; audio.setAttribute('aria-label', `Listen to take ${list.length-index}`);
    audio.onplay = () => {
      if (locked()) { audio.pause(); return; }
      document.querySelectorAll('audio').forEach(other => { if (other !== audio) other.pause(); });
    };
    const button = document.createElement('button'); button.className = 'button ' + (chosen ? 'primary' : 'light');
    button.textContent = chosen ? '✓ Selected' : 'Use this take'; button.disabled = locked();
    button.onclick = async () => {
      if (locked()) return;
      try {
        button.disabled = true;
        await api('/api/select', {method:'POST', body:JSON.stringify({sceneId:take.sceneId, takeId:take.id})});
        await refresh(); message('Take selected for the final export. You can move to the next scene.');
      } catch (error) { button.disabled = false; message(error.message, true); }
    };
    card.append(info, audio, button);
    const issues = [];
    if (take.quality?.rms < .003) issues.push('Very quiet audio. Listen before choosing this take.');
    if (take.quality?.clippedSamples > take.frames*.001) issues.push('The input was loud. Try a little more distance from the microphone.');
    if (take.seconds > take.targetSeconds+5) issues.push('Longer than the planned scene. It can be trimmed during editing.');
    if (take.text !== scene().text) issues.push('Recorded with an earlier script. That original text is kept with this take.');
    if (issues.length) { const warning = document.createElement('div'); warning.className = 'warning'; warning.textContent = issues.join(' '); card.append(warning); }
    $('takes').append(card);
  });
}

function updateControls() {
  if (!session) return;
  const recording = phase === 'recording';
  document.body.classList.toggle('capturing', recording || phase === 'countdown' || phase === 'preparing');
  $('record').disabled = locked() || openingMic;
  $('record-label').textContent = openingMic ? 'Waiting for permission…' : stream ? 'Start recording' : 'Enable microphone';
  $('record').hidden = recording || phase === 'countdown';
  $('stop').hidden = !recording;
  $('cancel').hidden = phase !== 'countdown';
  $('countdown').hidden = phase !== 'countdown';
  $('mic').disabled = locked() || openingMic;
  $('mic').textContent = openingMic ? 'Waiting for microphone permission…' : stream ? 'Release microphone' : 'Enable microphone';
  $('devices').disabled = locked() || openingMic || !stream;
  $('edit').disabled = locked();
  $('font-size').disabled = phase === 'processing';
  $('previous').disabled = locked() || sceneIndex === 0;
  $('next').disabled = locked() || sceneIndex === session.scenes.length - 1;
  $('close').disabled = locked();
  $('export').disabled = locked() || !Object.keys(session.selected).length;
  document.querySelectorAll('.scene-button, .take > button').forEach(b => b.disabled = locked());
  $('state-label').textContent = recording ? 'Recording' : phase === 'countdown' ? 'Get ready' : phase === 'processing' ? 'Saving WAV…' : phase === 'unsaved' ? 'Save needed' : stream ? 'Ready to record' : 'Microphone off';
  $('state-dot').classList.toggle('live', recording);
}

async function releaseMicrophone() {
  closingMic = true;
  stream?.getTracks().forEach(track => track.stop()); stream = null;
  capture?.disconnect(); input?.disconnect(); silence?.disconnect();
  if (context && context.state !== 'closed') await context.close();
  context = capture = input = silence = null;
  closingMic = false;
  $('level').style.width = '0%'; $('meter-label').textContent = 'Microphone released';
  $('sample-rate').textContent = session?.phoneClient ? 'Saved on recording PC' : 'Audio stays on this PC'; updateControls();
}

async function enableMicrophone(deviceId = '') {
  if (locked() || openingMic) return;
  openingMic = true; updateControls();
  try {
    if (stream) await releaseMicrophone();
    if (!window.isSecureContext) throw new Error('This page is not a trusted recording connection. On the PC, open http://127.0.0.1:48730. On your phone, open the HTTPS address after trusting its local CA certificate.');
    if (!navigator.mediaDevices?.getUserMedia || !window.AudioWorkletNode) throw new Error('Microphone recording is unavailable in this browser. Open this address directly in Chrome or Edge.');
    message('Allow microphone access in the browser, then check the input meter.');
    stream = await navigator.mediaDevices.getUserMedia({video:false, audio:{
      channelCount:1, echoCancellation:false, noiseSuppression:false, autoGainControl:false,
      ...(deviceId ? {deviceId:{exact:deviceId}} : {})
    }});
    context = new AudioContext(); await context.resume();
    await context.audioWorklet.addModule('/recorder.js');
    capture = new AudioWorkletNode(context, 'narration-capture');
    silence = context.createGain(); silence.gain.value = 0;
    input = context.createMediaStreamSource(stream);
    input.connect(capture); capture.connect(silence); silence.connect(context.destination);
    capture.port.onmessage = ({data}) => {
      if (data.type === 'meter') {
        const db = 20*Math.log10(Math.max(data.rms, .00001));
        $('level').style.width = `${Math.max(0, Math.min(100, (db+60)/60*100))}%`;
        $('level').classList.toggle('hot', data.peak >= .98);
        $('meter-label').textContent = data.peak >= .98 ? 'Input is loud' : data.rms < .003 ? 'Waiting for your voice' : `Input ${Math.round(db)} dB`;
      } else if (activeTake && data.id === activeTake.id) {
        if (data.type === 'started') {
          phase = 'recording'; startedAt = performance.now(); updateControls(); tick();
          message('Recording. Read at your own pace, then select Stop & save.');
        } else if (data.type === 'samples') chunks.push(data.samples);
        else if (data.type === 'finished') finishTake();
      }
    };
    for (const track of stream.getTracks()) track.addEventListener('ended', () => {
      if (closingMic) return;
      if (phase === 'recording') stopRecording();
      if (phase === 'countdown') cancelCountdown();
      message('The microphone disconnected. The captured audio will be saved. Re-enable the microphone for another take.', true);
      releaseMicrophone();
    });
    const activeDevice = stream.getAudioTracks()[0].getSettings().deviceId;
    const devices = (await navigator.mediaDevices.enumerateDevices()).filter(d => d.kind === 'audioinput');
    $('devices').replaceChildren();
    devices.forEach((device, index) => {
      const option = document.createElement('option'); option.value = device.deviceId;
      option.textContent = device.label || `Microphone ${index+1}`; $('devices').append(option);
    });
    $('devices').value = activeDevice;
    $('sample-rate').textContent = `${context.sampleRate/1000} kHz · Mono WAV`;
    message('Microphone ready. Speak once to check the meter, then start your scene.');
  } catch (error) {
    await releaseMicrophone();
    const details = error.name === 'NotAllowedError' ? 'Microphone access was not allowed. Allow it using the browser microphone control, then try again.' : error.name === 'NotFoundError' ? 'No microphone was found. Connect one, then try again.' : error.message;
    message(details, true);
  } finally { openingMic = false; updateControls(); }
}

function tick() {
  if (phase !== 'recording') return;
  const elapsed = (performance.now()-startedAt)/1000;
  $('clock').firstChild.textContent = minute(elapsed);
  $('clock').lastChild.textContent = '.'+Math.floor(elapsed*10)%10;
  if ($('follow').checked) {
    const position = Math.max(0, elapsed-1)*Number($('pace').value)/60;
    const phrases = [...$('script').querySelectorAll('.phrase')];
    let next = phrases.findIndex(p => position < Number(p.dataset.end));
    if (next < 0) next = phrases.length-1;
    if (next !== currentPhrase && next >= 0) {
      phrases.forEach((p, i) => p.classList.toggle('current', i === next));
      currentPhrase = next;
      const parent = $('prompter').getBoundingClientRect();
      const rect = phrases[next].getBoundingClientRect();
      if (rect.bottom > parent.bottom-20 || rect.top < parent.top) $('prompter').scrollTop += rect.top-parent.top-35;
    }
  }
  if (elapsed > 181) { stopRecording(); return; }
  requestAnimationFrame(tick);
}

async function startRecording() {
  if (!session || locked() || openingMic) return;
  if (!stream) { await enableMicrophone(); return; }
  phase = 'preparing'; updateControls();
  try {
    await context.resume();
    if (!stream.getAudioTracks().some(t => t.readyState === 'live')) throw new Error('The microphone is disconnected. Enable it again.');
    document.querySelectorAll('audio').forEach(audio => audio.pause());
    renderScript(); chunks = []; ending = false;
    activeTake = {id:crypto.randomUUID().replaceAll('-',''), sceneId:scene().id, text:scene().text, sampleRate:context.sampleRate};
    phase = 'countdown'; let count = 3;
    holdScreen();
    if (matchMedia('(max-width: 800px)').matches) document.querySelector('.script-card').scrollIntoView({block:'start', behavior:'smooth'});
    $('countdown-number').textContent = count; updateControls();
    countdownTimer = setInterval(() => {
      count--;
      if (count > 0) $('countdown-number').textContent = count;
      else {
        clearInterval(countdownTimer);
        phase = 'preparing'; updateControls();
        capture.port.postMessage({type:'begin', id:activeTake.id});
      }
    }, 1000);
  } catch (error) { phase = 'idle'; releaseScreen(); updateControls(); message(error.message, true); }
}

function cancelCountdown() {
  if (phase !== 'countdown') return;
  clearInterval(countdownTimer); activeTake = null; phase = 'idle'; updateControls();
  releaseScreen();
  message('Countdown cancelled. No take was recorded.');
}

function stopRecording() {
  if (phase !== 'recording') return;
  phase = 'processing'; updateControls();
  capture?.port.postMessage({type:'stop', id:activeTake.id});
  // If an unplugged microphone stops the audio thread, retain the already received PCM.
  stopTimer = setTimeout(() => finishTake(), 1600);
}

function wavFromChunks() {
  const frames = chunks.reduce((sum, chunk) => sum+chunk.length, 0);
  const bytes = new ArrayBuffer(44+frames*2), view = new DataView(bytes);
  const put = (offset, text) => [...text].forEach((c,i) => view.setUint8(offset+i,c.charCodeAt(0)));
  put(0,'RIFF'); view.setUint32(4,36+frames*2,true); put(8,'WAVE'); put(12,'fmt ');
  view.setUint32(16,16,true); view.setUint16(20,1,true); view.setUint16(22,1,true);
  view.setUint32(24,activeTake.sampleRate,true); view.setUint32(28,activeTake.sampleRate*2,true);
  view.setUint16(32,2,true); view.setUint16(34,16,true); put(36,'data'); view.setUint32(40,frames*2,true);
  let at=44, peak=0, squares=0, clippedSamples=0;
  for (const chunk of chunks) for (const sample of chunk) {
    const s = Number.isFinite(sample) ? Math.max(-1,Math.min(1,sample)) : 0;
    peak = Math.max(peak,Math.abs(s)); squares += s*s; if (Math.abs(s)>=.99) clippedSamples++;
    view.setInt16(at, Math.round(s*(s<0?32768:32767)), true); at+=2;
  }
  return {blob:new Blob([bytes], {type:'audio/wav'}), quality:{peak,rms:Math.sqrt(squares/Math.max(frames,1)),clippedSamples}, seconds:frames/activeTake.sampleRate};
}

function pendingStore(mode, value) {
  return new Promise((resolve,reject) => {
    const open=indexedDB.open('ghostlab-voice-recovery',1);
    open.onupgradeneeded=()=>open.result.createObjectStore('pending');
    open.onerror=()=>reject(open.error);
    open.onsuccess=()=>{
      const db=open.result, tx=db.transaction('pending',mode==='read'?'readonly':'readwrite');
      const table=tx.objectStore('pending');
      const request=mode==='read'?table.get('take'):mode==='write'?table.put(value,'take'):table.delete('take');
      let result; request.onsuccess=()=>result=request.result;
      tx.oncomplete=()=>{db.close();resolve(result);};
      tx.onerror=()=>{db.close();reject(tx.error);};
    };
  });
}

async function finishTake() {
  if (ending || !activeTake) return;
  ending = true; clearTimeout(stopTimer); phase = 'processing'; updateControls();
  releaseScreen();
  const recording = wavFromChunks(); chunks = [];
  if (recording.seconds < .1) { phase='idle'; activeTake=null; updateControls(); message('No audio arrived from the microphone. Check the input meter and try again.',true); return; }
  pendingTake = {metadata:{...activeTake, quality:recording.quality}, blob:recording.blob};
  activeTake = null;
  try { await pendingStore('write',pendingTake); } catch { /* A failed disk save still retains the in-memory WAV. */ }
  await savePending();
}

async function savePending() {
  if (!pendingTake) return;
  phase='processing'; updateControls(); message('Saving this take to your recordings folder…');
  let published = false;
  try {
    const result=await api('/api/takes',{method:'POST',headers:{'Content-Type':'audio/wav','X-Take-Metadata':encodeURIComponent(JSON.stringify(pendingTake.metadata))},body:pendingTake.blob});
    published = true;
    try { await pendingStore('clear'); } catch { /* The server save is idempotent on retry. */ }
    pendingTake=null; phase='idle';
    await refresh();
    $('clock').firstChild.textContent=minute(result.take.seconds);
    $('clock').lastChild.textContent='.'+Math.floor(result.take.seconds*10)%10;
    message(`Saved ${result.take.seconds.toFixed(1)} seconds. Listen below, then choose Use this take or record another.`);
  } catch (error) {
    if (published) {
      phase='idle'; updateControls();
      message('Your WAV was saved on the PC. The take list could not refresh; reload this page when the connection returns.', true);
      return;
    }
    phase='unsaved'; updateControls(); message(error.message+' Your finished audio is retained in this browser.',true);
    const retry=document.createElement('button'); retry.className='text-button'; retry.textContent='Retry save'; retry.onclick=savePending;
    const link=document.createElement('a'); const url=URL.createObjectURL(pendingTake.blob); objectUrls.push(url);
    link.href=url; link.download=`${pendingTake.metadata.sceneId}_recovered.wav`; link.textContent='Download WAV';
    $('message').append(retry,link);
  }
}

$('mic').onclick=()=>stream?releaseMicrophone():enableMicrophone();
$('devices').onchange=()=>enableMicrophone($('devices').value);
$('record').onclick=startRecording; $('stop').onclick=stopRecording; $('cancel').onclick=cancelCountdown;
$('previous').onclick=()=>chooseScene(sceneIndex-1); $('next').onclick=()=>chooseScene(sceneIndex+1);
$('font-size').oninput=()=>{fontSize=Number($('font-size').value);document.documentElement.style.setProperty('--reading-size',fontSize+'px');};
$('pace').oninput=()=>{$('pace-label').textContent=$('pace').value+' wpm';};
$('follow').onchange=()=>{currentPhrase=-1;if(!$('follow').checked)document.querySelectorAll('.phrase').forEach(p=>p.classList.remove('current'));};
$('export').onclick=()=>{if(!locked())window.location.assign('/api/export');};
$('folder').onclick=async()=>{try{await api('/api/folder',{method:'POST',body:'{}'});}catch(error){message(error.message,true);}};
$('edit').onclick=()=>{if(locked())return;$('edit-text').value=scene().text;$('edit-dialog').showModal();};
$('edit-cancel').onclick=()=>$('edit-dialog').close();
$('edit-form').onsubmit=async event=>{
  event.preventDefault();
  try {await api('/api/script',{method:'POST',body:JSON.stringify({sceneId:scene().id,text:$('edit-text').value})});await refresh();renderScript();$('edit-dialog').close();message('Script saved. Earlier takes keep their original words.');}
  catch(error){message(error.message,true);}
};
$('close').onclick=async()=>{
  if(locked())return;
  await releaseMicrophone();
  try{await api('/api/shutdown',{method:'POST',body:'{}'});message('Studio closed. Your files are saved. You can close this window.');document.querySelectorAll('button,select,input').forEach(b=>b.disabled=true);}
  catch(error){message(error.message,true);}
};
window.addEventListener('keydown',event=>{
  if(event.target.matches('input,textarea,select,audio')||$('edit-dialog').open||event.ctrlKey||event.metaKey||event.altKey)return;
  if(event.code==='Space'&&phase==='recording'){event.preventDefault();stopRecording();}
  else if(event.key.toLowerCase()==='r'&&phase==='idle'){event.preventDefault();startRecording();}
  else if(event.key==='Escape'&&phase==='countdown')cancelCountdown();
  else if(event.key==='ArrowRight'&&!locked()){event.preventDefault();chooseScene(sceneIndex+1);}
  else if(event.key==='ArrowLeft'&&!locked()){event.preventDefault();chooseScene(sceneIndex-1);}
});
window.addEventListener('beforeunload',event=>{if(locked()){event.preventDefault();event.returnValue='';}});
window.addEventListener('pagehide',()=>{stream?.getTracks().forEach(track=>track.stop());objectUrls.forEach(url=>URL.revokeObjectURL(url));});
document.addEventListener('visibilitychange',()=>{
  if (document.visibilityState === 'visible' && (phase === 'recording' || phase === 'countdown')) holdScreen();
});

(async()=>{
  try {
    session=await api('/api/session');
    const saved=Number(localStorage.getItem('voice-scene')||0);
    chooseScene(Number.isInteger(saved)?Math.max(0,Math.min(session.scenes.length-1,saved)):0);
    renderStorage();
    if (session.phoneClient) $('sample-rate').textContent = 'Saved on recording PC';
    message('Choose a scene, then use the large Enable microphone button. After allowing access, it becomes Start recording.');
    try{pendingTake=await pendingStore('read');}catch{pendingTake=null;}
    if(pendingTake){sceneIndex=Math.max(0,session.scenes.findIndex(s=>s.id===pendingTake.metadata.sceneId));chooseScene(sceneIndex);await savePending();}
  } catch(error){message('Cannot load the local studio. '+error.message,true);}
})();
