import { render, screen } from "@solidjs/testing-library";
import { createSignal } from "solid-js";
import { afterEach, describe, expect, it, vi } from "vitest";
import { Toast } from "./Toast";

describe("Toast", () => {
  afterEach(() => {
    vi.useRealTimers();
  });

  it("shows a message and hides it automatically", () => {
    vi.useFakeTimers();
    render(() => <Toast message="Rent due Nov 30, 2026 marked paid." />);

    const toast = screen.getByRole("status");
    expect(toast.textContent).toBe("Rent due Nov 30, 2026 marked paid.");
    expect(toast.classList.contains("is-visible")).toBe(true);

    vi.advanceTimersByTime(3000);

    expect(toast.textContent).toBe("");
    expect(toast.classList.contains("is-visible")).toBe(false);
  });

  it("restarts the timer when a new message arrives", () => {
    vi.useFakeTimers();
    const [message, setMessage] = createSignal("Rent marked paid.");
    render(() => <Toast message={message()} />);

    vi.advanceTimersByTime(2000);
    setMessage("Rent marked pending.");

    const toast = screen.getByRole("status");
    expect(toast.textContent).toBe("Rent marked pending.");
    expect(toast.classList.contains("is-visible")).toBe(true);

    vi.advanceTimersByTime(2999);
    expect(toast.classList.contains("is-visible")).toBe(true);

    vi.advanceTimersByTime(1);
    expect(toast.textContent).toBe("");
    expect(toast.classList.contains("is-visible")).toBe(false);
  });

  it("stays hidden without a message", () => {
    render(() => <Toast message="" />);

    const toast = screen.getByRole("status");
    expect(toast.textContent).toBe("");
    expect(toast.classList.contains("is-visible")).toBe(false);
  });
});
