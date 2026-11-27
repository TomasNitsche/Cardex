// Intro splash: a payment card turning twice around its vertical axis, "CARDEX".
// It stays until the page has loaded and the card has finished whole turns, is held for HOLD ms so the text
// can be read, and then fades out. Timing is clock based (not animation events), so it also works in
// throttled/background tabs.
(function () {
    var splash = document.getElementById('cardex-splash');
    if (!splash) return;

    var DELAY = 200;   // ms, must match the animation delay of .cs-spin in cardex.css
    var TURN = 3200;   // ms, must match the animation duration of .cs-spin (two full turns)
    var HOLD = 500;    // ms, extra time the finished splash stays visible before fading out
    var MAX = 20000;   // safety net: never block the app longer than this
    var reduced = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    var start = performance.now();
    var loaded = document.readyState === 'complete';
    var done = false;
    var ending = false;

    if (!loaded) window.addEventListener('load', function () { loaded = true; });

    function dismiss() {
        if (done) return;
        done = true;
        splash.classList.add('cs-hide');
        setTimeout(function () { splash.remove(); }, 700);
    }

    function finishSoon() {
        if (ending) return;
        ending = true;
        setTimeout(dismiss, HOLD);
    }

    function tick() {
        if (done || ending) return;
        var elapsed = performance.now() - start;

        if (reduced) {
            if (loaded && elapsed > 800) return finishSoon();
        } else if (loaded && elapsed >= DELAY + TURN) {
            // wait for the end of the current spin so the card never stops mid-rotation
            var intoTurn = (elapsed - DELAY) % TURN;
            if (intoTurn < 120 || elapsed > DELAY + TURN * 2) return finishSoon();
        }

        if (elapsed > MAX) return dismiss();
        setTimeout(tick, 40);
    }

    tick();
})();
