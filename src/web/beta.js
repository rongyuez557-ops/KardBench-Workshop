document.addEventListener('visibilitychange',()=>{if(document.hidden){keepDraft();save12()}});
window.addEventListener('resize',()=>{if(ws)B.svgResize(ws);if(bench12)B.svgResize(bench12)});
document.querySelector('#space').addEventListener('pointerdown',()=>document.body.classList.remove('props'));
