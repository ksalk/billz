import { createEffect, createSignal, onCleanup } from "solid-js";

const DEFAULT_DURATION_MS = 3000;

interface ToastProps {
  message: string;
  durationMs?: number;
}

export function Toast(props: ToastProps) {
  const [visible, setVisible] = createSignal(props.message.length > 0);
  let timer: ReturnType<typeof setTimeout> | undefined;

  createEffect(() => {
    const message = props.message;

    if (timer) {
      clearTimeout(timer);
      timer = undefined;
    }

    if (!message) {
      setVisible(false);
      return;
    }

    setVisible(true);
    timer = setTimeout(() => {
      timer = undefined;
      setVisible(false);
    }, props.durationMs ?? DEFAULT_DURATION_MS);
  });

  onCleanup(() => {
    if (timer) {
      clearTimeout(timer);
    }
  });

  return (
    <p
      class="toast"
      classList={{ "is-visible": visible() }}
      role="status"
      aria-live="polite"
      aria-atomic="true"
    >
      {visible() ? props.message : ""}
    </p>
  );
}
