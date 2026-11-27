// Карусель экрана выбора. Здесь, а не на C#: при перетаскивании карты двигаются на каждый кадр,
// и перерисовка всех карт через Blazor на телефоне не успевала бы. C# узнаёт только итоговую карту.

const CardWidth = 236;
const StageHeight = 382;
const WidthShare = 0.615;
const ReservedGaps = 22; // отступы между блоками экрана, которые не входят в их высоту
const MaxScale = 1.25;
const MinScale = 0.55;
const PixelsPerCard = 150;
const DragThreshold = 6;
const FlickSpeed = 0.35; // пикселей в миллисекунду
const Overscroll = 0.35;
const MaxVisibleDistance = 2.5; // дальние карты целиком закрыты ближними, рисовать их незачем
const FollowTime = 35; // мс, за которые карты проходят около двух третей пути до пальца

// Поза карты по её расстоянию от центра: центральная смотрит прямо, соседние развёрнуты веером.
function pose(distance, scale) {
    const side = distance < 0 ? -1 : 1;
    const away = Math.min(Math.abs(distance), 4.5);
    const near = Math.min(away, 1);
    const far = Math.max(0, away - 1);
    const x = side * (near * 146 + far * 13) * scale;
    const z = (-near * 100 - far * 28) * scale;
    const rotation = -side * near * 64;
    return {
        transform: `translateX(${x}px) translateZ(${z}px) rotateY(${rotation}deg) scale(${scale})`,
        dim: Math.min(0.62, near * 0.32 + far * 0.1),
        opacity: away > 3.6 ? Math.max(0, 1 - (away - 3.6) * 1.4) : 1,
    };
}

export function attach(stage, dotNet, initial) {
    let active = initial;
    let position = initial;
    let target = initial; // куда карты ведёт палец; position догоняет это значение
    let scale = 1;
    let drag = null;
    let ignoreNextClick = false;
    let items = [];
    let isFollowing = false;
    let lastFrame = 0;

    const collectCards = () => {
        items = [...stage.querySelectorAll('.cs-card')].map((card) => ({
            card,
            shade: card.querySelector('.cs-shade'),
            index: Number(card.dataset.i),
        }));
    };
    const lastIndex = () => items.length - 1;

    // Пишем только то, что влияет на саму карту: наследуемая CSS-переменная заставила бы браузер
    // на каждое движение пальца пересчитывать стили всех элементов всех карт.
    const layout = () => {
        const front = Math.round(position);
        for (const item of items) {
            const distance = item.index - position;
            const isVisible = Math.abs(distance) <= MaxVisibleDistance;
            if (isVisible !== item.isVisible) {
                item.card.style.visibility = isVisible ? '' : 'hidden';
                item.isVisible = isVisible;
            }
            if (!isVisible) continue;

            const p = pose(distance, scale);
            item.card.style.transform = p.transform;
            item.shade.style.opacity = p.dim;
            if (p.opacity !== item.opacity) {
                item.card.style.opacity = p.opacity;
                item.opacity = p.opacity;
            }
            // Порядок наложения зависит от того, какая карта впереди, а не от точного расстояния: каждая
            // его смена заставляет браузер заново собирать слои, и при медленном свайпе это давало рывки.
            const zIndex = 100 - Math.abs(item.index - front);
            if (zIndex !== item.zIndex) {
                item.card.style.zIndex = zIndex;
                item.zIndex = zIndex;
            }
        }
    };

    // Карты не привязаны к пальцу жёстко, а догоняют его за несколько кадров. Safari отдаёт координаты
    // касания целыми пикселями и не в такт кадрам, поэтому при медленном свайпе карты шли бы ступеньками.
    const follow = (now) => {
        if (!drag?.moving) {
            isFollowing = false;
            return;
        }

        const elapsed = lastFrame ? Math.max(0, Math.min(50, now - lastFrame)) : 16;
        lastFrame = now;
        position += (target - position) * (1 - Math.exp(-elapsed / FollowTime));
        layout();

        if (Math.abs(target - position) > 0.0005) requestAnimationFrame(follow);
        else isFollowing = false;
    };

    const startFollowing = () => {
        if (isFollowing) return;
        isFollowing = true;
        lastFrame = 0;
        requestAnimationFrame(follow);
    };

    // Подпись и кнопки занимают сколько им нужно, а карточка получает остаток экрана.
    const measure = () => {
        const screen = stage.parentElement;
        const others = [...screen.children]
            .filter((el) => el !== stage && getComputedStyle(el).position !== 'absolute')
            .reduce((sum, el) => sum + el.offsetHeight, 0);
        const free = screen.clientHeight - others - ReservedGaps;

        scale = Math.max(MinScale, Math.min(MaxScale, free / StageHeight, stage.clientWidth * WidthShare / CardWidth));
        stage.style.height = `${StageHeight * scale}px`;
        layout();
    };

    // Перерисовка на C# занимает основной поток, поэтому она идёт, когда анимация карт уже запущена:
    // дальше её ведёт видеокарта, и задержка не будет заметна. Во время свайпа C# не вызывается вовсе.
    const setActive = (index) => {
        if (index === active) return;
        active = index;
        requestAnimationFrame(() => requestAnimationFrame(() => dotNet.invokeMethodAsync('OnActiveChanged', index)));
    };

    const moveTo = (index) => {
        position = Math.max(0, Math.min(lastIndex(), index));
        target = position;
        setActive(position);
        layout();
    };

    const onDown = (e) => {
        ignoreNextClick = false;
        drag = { x: e.clientX, y: e.clientY, start: position, pointerId: e.pointerId, moving: false, ignored: false, lastX: e.clientX, lastTime: e.timeStamp, speed: 0 };
    };

    const onMove = (e) => {
        if (!drag || drag.ignored) return;

        const dx = e.clientX - drag.x;
        const dy = e.clientY - drag.y;
        if (!drag.moving) {
            if (Math.abs(dx) < DragThreshold && Math.abs(dy) < DragThreshold) return;
            if (Math.abs(dy) > Math.abs(dx)) {
                drag.ignored = true;
                return;
            }
            drag.moving = true;
            stage.setPointerCapture(drag.pointerId);
            stage.classList.add('dragging');
            dotNet.invokeMethodAsync('OnDragStarted');
        }

        const elapsed = e.timeStamp - drag.lastTime;
        if (elapsed > 0) drag.speed = (e.clientX - drag.lastX) / elapsed;
        drag.lastX = e.clientX;
        drag.lastTime = e.timeStamp;

        target = Math.max(-Overscroll, Math.min(lastIndex() + Overscroll, drag.start - dx / (PixelsPerCard * scale)));
        startFollowing();
    };

    const onUp = (e) => {
        const finished = drag;
        drag = null;
        if (!finished) return;

        ignoreNextClick = finished.moving || finished.ignored;
        if (!finished.moving) return;

        stage.classList.remove('dragging');

        // Быстрый свайп переводит на следующую карту, даже если палец прошёл мало. Скорость считается
        // только по последним движениям: палец мог остановиться и лишь потом подняться.
        const isFlick = e.timeStamp - finished.lastTime < 80 && Math.abs(finished.speed) > FlickSpeed;
        // Решает положение пальца, а не карт: они могли ещё не догнать его.
        moveTo(isFlick
            ? (finished.speed < 0 ? Math.ceil(target) : Math.floor(target))
            : Math.round(target));
    };

    const onCancel = () => {
        const wasMoving = drag?.moving;
        drag = null;
        if (!wasMoving) return;

        stage.classList.remove('dragging');
        moveTo(Math.round(target));
    };

    // Нажатие определяет браузер: касание, начавшее прокрутку или свайп, кликом не считается.
    const onClick = (e) => {
        if (ignoreNextClick) {
            ignoreNextClick = false;
            return;
        }
        const card = e.target.closest('[data-i]');
        if (!card) return;

        const index = Number(card.dataset.i);
        if (index === active) dotNet.invokeMethodAsync('OnActiveCardTapped');
        else moveTo(index);
    };

    const onKey = (e) => {
        if (e.key === 'ArrowRight') moveTo(active + 1);
        else if (e.key === 'ArrowLeft') moveTo(active - 1);
        else if (e.key === 'Enter') dotNet.invokeMethodAsync('OnActiveCardTapped');
    };

    stage.addEventListener('pointerdown', onDown);
    stage.addEventListener('pointermove', onMove);
    stage.addEventListener('pointerup', onUp);
    stage.addEventListener('pointercancel', onCancel);
    stage.addEventListener('click', onClick);
    stage.addEventListener('keydown', onKey);

    const resize = new ResizeObserver(measure);
    resize.observe(stage.parentElement);

    collectCards();
    measure();
    stage.classList.add('ready');

    return {
        // Набор карт изменился или карту выбрали снаружи: C# уже знает, какая выбрана.
        show(index) {
            active = index;
            position = index;
            target = index;
            collectCards();
            layout();
        },
        dispose() {
            resize.disconnect();
            stage.removeEventListener('pointerdown', onDown);
            stage.removeEventListener('pointermove', onMove);
            stage.removeEventListener('pointerup', onUp);
            stage.removeEventListener('pointercancel', onCancel);
            stage.removeEventListener('click', onClick);
            stage.removeEventListener('keydown', onKey);
        },
    };
}
