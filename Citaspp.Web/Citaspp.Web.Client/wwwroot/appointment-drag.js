const registrations = new WeakMap();

export function attachAppointmentDrag(container, dotNetReference) {
    if (registrations.has(container)) {
        return;
    }

    let activePointer;
    let activeDropTarget;
    let suppressClickUntil = 0;

    function findSlot(x, y) {
        const track = document.elementsFromPoint(x, y)
            .map(element => element.closest?.(".day-track"))
            .find(element => element && container.contains(element));
        if (!track) {
            return null;
        }

        const trackBounds = track.getBoundingClientRect();
        if (y < trackBounds.top || y > trackBounds.bottom) {
            return null;
        }

        let nearestSlot = null;
        let nearestDistance = Number.POSITIVE_INFINITY;
        for (const slot of track.querySelectorAll(".empty-slot")) {
            const bounds = slot.getBoundingClientRect();
            const distance = Math.hypot(
                x - (bounds.left + bounds.width / 2),
                y - (bounds.top + 12));
            if (distance < nearestDistance) {
                nearestSlot = slot;
                nearestDistance = distance;
            }
        }

        return nearestSlot;
    }

    function setDropTarget(slot) {
        if (activeDropTarget === slot) {
            return;
        }

        activeDropTarget?.classList.remove("drop-target");
        activeDropTarget = slot;
        activeDropTarget?.classList.add("drop-target");
    }

    function clearActivePointer() {
        activePointer?.card.classList.remove("dragging");
        activePointer = undefined;
        setDropTarget(null);
    }

    function handlePointerDown(event) {
        if (!event.isPrimary || (event.pointerType === "mouse" && event.button !== 0)) {
            return;
        }

        const card = event.target.closest?.(".appointment-card[data-appointment-id]");
        if (!card || !container.contains(card)) {
            return;
        }

        activePointer = {
            card,
            pointerId: event.pointerId,
            startX: event.clientX,
            startY: event.clientY,
            dragging: false
        };
    }

    function handlePointerMove(event) {
        if (!activePointer || activePointer.pointerId !== event.pointerId) {
            return;
        }

        if (!activePointer.dragging) {
            const distance = Math.hypot(event.clientX - activePointer.startX, event.clientY - activePointer.startY);
            if (distance < 8) {
                return;
            }

            activePointer.dragging = true;
            activePointer.card.classList.add("dragging");
        }

        event.preventDefault();
        setDropTarget(findSlot(event.clientX, event.clientY));
    }

    function handlePointerUp(event) {
        if (!activePointer || activePointer.pointerId !== event.pointerId) {
            return;
        }

        const pointer = activePointer;
        const slot = pointer.dragging ? findSlot(event.clientX, event.clientY) : null;
        clearActivePointer();
        if (!pointer.dragging) {
            return;
        }

        event.preventDefault();
        suppressClickUntil = performance.now() + 700;
        if (!slot) {
            return;
        }

        const appointmentId = Number(pointer.card.dataset.appointmentId);
        const workerId = Number(slot.dataset.workerId);
        dotNetReference.invokeMethodAsync(
            "OnAppointmentDropped",
            appointmentId,
            slot.dataset.day,
            slot.dataset.time,
            workerId)
            .catch(error => console.error("No se pudo mover la cita desde la agenda.", error));
    }

    function handlePointerCancel(event) {
        if (activePointer?.pointerId === event.pointerId) {
            clearActivePointer();
        }
    }

    function handleClick(event) {
        if (performance.now() <= suppressClickUntil) {
            suppressClickUntil = 0;
            event.preventDefault();
            event.stopImmediatePropagation();
        }
    }

    container.addEventListener("pointerdown", handlePointerDown);
    container.addEventListener("click", handleClick, true);
    window.addEventListener("pointermove", handlePointerMove, { passive: false });
    window.addEventListener("pointerup", handlePointerUp);
    window.addEventListener("pointercancel", handlePointerCancel);
    registrations.set(container, {
        handlePointerDown,
        handleClick,
        handlePointerMove,
        handlePointerUp,
        handlePointerCancel,
        clearActivePointer
    });
}

export function detachAppointmentDrag(container) {
    const registration = registrations.get(container);
    if (!registration) {
        return;
    }

    container.removeEventListener("pointerdown", registration.handlePointerDown);
    container.removeEventListener("click", registration.handleClick, true);
    window.removeEventListener("pointermove", registration.handlePointerMove);
    window.removeEventListener("pointerup", registration.handlePointerUp);
    window.removeEventListener("pointercancel", registration.handlePointerCancel);
    registration.clearActivePointer();
    registrations.delete(container);
}
