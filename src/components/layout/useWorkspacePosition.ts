import { useLayoutEffect, useRef } from "react";
import { useLocation, useNavigationType } from "react-router-dom";
interface Position {
  pointer: boolean;
  y: number;
  x: number;
  target?: string;
  index: number;
}
export function useWorkspacePosition() {
  const { key, pathname } = useLocation();
  const action = useNavigationType();
  const memory = useRef(new Map<string, Position>());
  useLayoutEffect(() => {
    const main = document.getElementById("portal-main");
    if (!main) return;
    const saved = memory.current;
    const previous = history.scrollRestoration;
    history.scrollRestoration = "manual";
    const position = action === "POP" ? saved.get(key) : undefined;
    const remember = (e: MouseEvent) => {
      const el =
        e.target instanceof Element ? e.target.closest<HTMLElement>("a,button[data-row]") : null;
      if (!el || !main.contains(el)) return;
      const target = el.getAttribute("href") ?? el.dataset.row;
      const matches = Array.from(main.querySelectorAll<HTMLElement>("a,button[data-row]")).filter(
        (a) => (a.getAttribute("href") ?? a.dataset.row) === target,
      );
      saved.set(key, {
        pointer: e.detail > 0,
        y: window.scrollY,
        x: el.closest(".academic-scroll")?.scrollLeft ?? 0,
        target,
        index: matches.indexOf(el),
      });
      if (saved.size > 60) saved.delete(saved.keys().next().value ?? "");
    };
    main.addEventListener("click", remember, true);
    const observer = new MutationObserver(restore);
    function restore() {
      if (!position) return;
      const el = Array.from(main?.querySelectorAll<HTMLElement>("a,button[data-row]") ?? []).filter(
        (a) => (a.getAttribute("href") ?? a.dataset.row) === position.target,
      )[position.index];
      if (!el) return;
      observer.disconnect();
      if (position.pointer) {
        el.dataset.pointerReturn = "true";
        const reset = () => {
          delete el.dataset.pointerReturn;
          el.removeEventListener("blur", reset);
          el.removeEventListener("keydown", reset);
        };
        el.addEventListener("blur", reset);
        el.addEventListener("keydown", reset);
      }
      el.focus({ preventScroll: true });
      const region = el.closest(".academic-scroll");
      if (region) region.scrollLeft = position.x;
      window.scrollTo(0, position.y);
    }
    if (position) {
      observer.observe(main, { childList: true, subtree: true });
      restore();
    } else if (
      action === "PUSH" &&
      !location.hash &&
      !new URLSearchParams(location.search).has("file")
    )
      window.scrollTo(0, 0);
    const timer = window.setTimeout(() => observer.disconnect(), 8000);
    return () => {
      main.removeEventListener("click", remember, true);
      observer.disconnect();
      clearTimeout(timer);
      history.scrollRestoration = previous;
    };
  }, [key, action, pathname]);
}
