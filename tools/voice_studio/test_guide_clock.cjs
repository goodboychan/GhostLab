const assert = require('node:assert/strict');
const {ShotClock} = require('./guide-clock.js');
let passed = 0;
function check(name, fn) { fn(); passed++; console.log(`PASS ${name}`); }
function fixture() {
  let ms=0;
  const clock=new ShotClock([{at:0,title:'prepare'},{at:10,title:'press'},{at:20,title:'finish'}],()=>ms);
  return {clock, time:seconds=>{ms=seconds*1000;}};
}
check('each cue fires once and completion freezes elapsed time',()=>{
  const {clock:c,time}=fixture(); c.start(); assert.equal(c.tick().title,'prepare');assert.equal(c.tick(),null);
  time(10);assert.equal(c.tick().title,'press');time(20);assert.equal(c.tick().title,'finish');
  time(80);assert.equal(c.elapsed,20);assert.equal(c.state,'done');assert.equal(c.tick(),null);
});
check('pause excludes time away and does not skip the next cue',()=>{
  const {clock:c,time}=fixture();c.start();c.tick();time(6);c.pause();time(3606);assert.equal(c.elapsed,6);
  c.resume();time(3610);assert.equal(c.tick().title,'press');
});
check('extra time shifts only future cues',()=>{
  const {clock:c,time}=fixture();c.start();c.tick();time(7);c.delay(10);
  assert.equal(c.cues[0].at,0);time(10);assert.equal(c.tick(),null);time(20);assert.equal(c.tick().title,'press');
  time(30);assert.equal(c.tick().title,'finish');
});
check('repeat restarts the current slot without doubling future cues',()=>{
  const {clock:c,time}=fixture();c.start();c.tick();time(10);c.tick();time(16);
  assert.equal(c.seek(1).title,'press');assert.equal(c.elapsed,10);time(25);assert.equal(c.tick(),null);
  time(26);assert.equal(c.tick().title,'finish');
});
check('late timer pauses instead of speaking several stale instructions',()=>{
  const {clock:c,time}=fixture();c.start();c.tick();time(40);
  assert.equal(c.tick().interrupted,true);assert.equal(c.state,'paused');assert.equal(c.elapsed,10);
  c.resume();assert.equal(c.tick().title,'press');assert.equal(c.tick(),null);
});
check('navigation while paused stays paused and resumes at the chosen cue',()=>{
  const {clock:c,time}=fixture();c.start();c.tick();time(10);c.tick();c.pause();
  assert.equal(c.seek(0).title,'prepare');assert.equal(c.state,'paused');time(50);assert.equal(c.elapsed,0);
  c.resume();time(60);assert.equal(c.tick().title,'press');
});
check('stop prevents later callbacks from advancing the take',()=>{
  const {clock:c,time}=fixture();c.start();c.tick();time(4);c.stop();time(100);
  assert.equal(c.tick(),null);assert.equal(c.elapsed,4);assert.equal(c.seek(-1),null);
});
const fs=require('node:fs'),vm=require('node:vm');
const context={window:{}};vm.runInNewContext(fs.readFileSync(__dirname+'/guide-data.js','utf8'),context);
check('every scene has bilingual ordered cues and an explicit recording-stop instruction',()=>{
  const shots=context.window.GhostLabShots;assert.equal(shots.length,7);
  for(const s of shots){
    assert.ok(s.prep.ko&&s.prep.en);assert.equal(s.cues[0].at,0);
    s.cues.forEach((cue,i)=>{assert.ok(cue.ko&&cue.en);if(i)assert.ok(cue.at>s.cues[i-1].at);});
    assert.match(s.cues.at(-1).en,/Stop the Quest/i);
  }
});
console.log(`${passed} shot-guide checks passed.`);
