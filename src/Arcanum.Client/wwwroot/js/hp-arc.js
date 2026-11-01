// Жесты по дуге хитов. Здесь, а не на C#: Blazor не умеет захватывать указатель и слушает колёсико
// пассивно, поэтому не может отменить прокрутку страницы только при открытой панели.

const PixelsPerStep = 7;
const SwipeThreshold = 12;
const HorizontalRatio = 2;
const WheelThreshold = 25;

// macOS по умолчанию использует «естественную» прокрутку: знаки deltaX и deltaY обратны движению пальцев.
// Safari сообщает эту настройку, Chrome нет, поэтому там берётся значение macOS по умолчанию.
function isDirectionInverted(e) {
    return e.webkitDirectionInvertedFromDevice ?? /Mac/.test(navigator.platform);
}

// Больше нуля, когда пальцы или колесо идут вправо либо вверх: тогда число должно расти.
function wheelAmount(e) {
    const inverted = isDirectionInverted(e);
    return Math.abs(e.deltaX) > Math.abs(e.deltaY)
        ? (inverted ? -e.deltaX : e.deltaX)
        : (inverted ? e.deltaY : -e.deltaY);
}

export function attach(element, dotNet) {
    let drag = null;
    let wheelSum = 0;
    let ignoreNextClick = false;

    const onDown = (e) => {
        ignoreNextClick = false;
        drag = { x: e.clientX, y: e.clientY, pointerId: e.pointerId, swiping: false, ignored: false, steps: 0 };
    };

    const onMove = (e) => {
        if (!drag || drag.ignored) return;

        if (!drag.swiping) {
            const dx = e.clientX - drag.x;
            const dy = e.clientY - drag.y;
            if (Math.abs(dx) < SwipeThreshold && Math.abs(dy) < SwipeThreshold) return;

            // Прокрутка редко идёт строго вертикально, поэтому свайпом считается только явно горизонтальное
            // движение. Решение принимается один раз, в начале жеста.
            if (Math.abs(dx) < Math.abs(dy) * HorizontalRatio) {
                drag.ignored = true;
                return;
            }
            drag.swiping = true;
            drag.x = e.clientX; // Отсчёт от этой точки: иначе число сразу прыгнуло бы на величину порога.
            element.setPointerCapture(drag.pointerId);
            dotNet.invokeMethodAsync('OnSwipeStarted');
            return;
        }

        const steps = Math.round((e.clientX - drag.x) / PixelsPerStep);
        if (steps !== drag.steps) {
            dotNet.invokeMethodAsync('OnAmountDelta', steps - drag.steps);
            drag.steps = steps;
        }
    };

    const onUp = () => {
        // После перетаскивания мышью браузер всё равно пришлёт клик, и он не должен переключать панель.
        ignoreNextClick = drag !== null && (drag.swiping || drag.ignored);
        drag = null;
    };

    const onCancel = () => { drag = null; };

    // Нажатие определяет сам браузер: касание, которое останавливает инерцию прокрутки, кликом не считается.
    const onClick = () => {
        if (ignoreNextClick) {
            ignoreNextClick = false;
            return;
        }
        dotNet.invokeMethodAsync('OnTap');
    };

    const onWheel = (e) => {
        if (!element.classList.contains('open')) return;

        e.preventDefault();
        wheelSum += wheelAmount(e);
        if (Math.abs(wheelSum) < WheelThreshold) return;

        const step = wheelSum > 0 ? 1 : -1;
        wheelSum = 0;
        dotNet.invokeMethodAsync('OnAmountDelta', step);
    };

    element.addEventListener('pointerdown', onDown);
    element.addEventListener('pointermove', onMove);
    element.addEventListener('pointerup', onUp);
    element.addEventListener('pointercancel', onCancel);
    element.addEventListener('click', onClick);
    element.addEventListener('wheel', onWheel, { passive: false });

    return {
        dispose() {
            element.removeEventListener('pointerdown', onDown);
            element.removeEventListener('pointermove', onMove);
            element.removeEventListener('pointerup', onUp);
            element.removeEventListener('pointercancel', onCancel);
            element.removeEventListener('click', onClick);
            element.removeEventListener('wheel', onWheel);
        },
    };
}
