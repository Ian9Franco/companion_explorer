"use client";

import { useEffect, useState } from "react";
import { Brand, brandAnimatedLogo, brandLogoUrl } from "../../lib/api";

const STILL_MS = 7000;

type Clock = {
  playing: boolean;
  listeners: Set<(playing: boolean) => void>;
  timer: number;
};

const clocks = new Map<string, Clock>();

function ensureClock(url: string, playMs: number): Clock {
  const existing = clocks.get(url);
  if (existing) return existing;

  const clock: Clock = { playing: false, listeners: new Set(), timer: 0 };
  const step = (playing: boolean) => {
    clock.playing = playing;
    for (const listener of clock.listeners) listener(playing);
    clock.timer = window.setTimeout(() => step(!playing), playing ? playMs : STILL_MS);
  };
  clock.timer = window.setTimeout(() => step(true), STILL_MS);
  clocks.set(url, clock);

  const preloadMotion = new Image();
  preloadMotion.src = url;
  return clock;
}

function preloadStill(url: string | null) {
  if (!url) return;
  const img = new Image();
  img.src = url;
}

function usePulsingLogo(still: string | null, animated: string | null, playMs: number | null): string | null {
  const [src, setSrc] = useState(still);

  useEffect(() => {
    setSrc(still);
    preloadStill(still);
    if (!still || !animated || !playMs) return;

    const clock = ensureClock(animated, playMs);
    const apply = (playing: boolean) => setSrc(playing ? animated : still);
    apply(clock.playing);
    clock.listeners.add(apply);
    return () => {
      clock.listeners.delete(apply);
      if (clock.listeners.size === 0) {
        window.clearTimeout(clock.timer);
        clocks.delete(animated);
      }
    };
  }, [still, animated, playMs]);

  return src;
}

export function BrandLogo({
  brand,
  brainMode = false,
  className,
  fallback = true,
  title,
  pulse = false
}: {
  brand: Brand | null;
  brainMode?: boolean;
  className: string;
  fallback?: boolean;
  title?: string;
  /** Play the animated logo once every ~7s; off for toolbar toggle (static PNG). */
  pulse?: boolean;
}) {
  const still = brandLogoUrl(brand, brainMode);
  const motionLogo = brandAnimatedLogo(brand, brainMode);
  const pulsingSrc = usePulsingLogo(still, motionLogo?.url ?? null, motionLogo?.ms ?? null);
  const src = pulse ? pulsingSrc : still;
  if (!src) return fallback ? <span className="sidebar-logo-fallback" /> : null;
  return <img src={src} alt="" className={className} title={title} draggable={false} />;
}
