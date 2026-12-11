"use client";

import { useEffect, useState } from "react";
import { Brand, brandAnimatedLogo, brandLogoUrl } from "../../lib/api";

const STILL_MS = 7000;

export type BrandLogoMotion = "static" | "pulse" | "gif";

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

function preloadImage(url: string | null) {
  if (!url) return;
  const img = new Image();
  img.src = url;
}

function usePulsingLogo(still: string | null, animated: string | null, playMs: number | null): string | null {
  const [src, setSrc] = useState(still);

  useEffect(() => {
    setSrc(still);
    preloadImage(still);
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
  motion = "static"
}: {
  brand: Brand | null;
  brainMode?: boolean;
  className: string;
  fallback?: boolean;
  title?: string;
  /** static = PNG; pulse = PNG then GIF every ~7s; gif = animated asset only. */
  motion?: BrandLogoMotion;
}) {
  const still = brandLogoUrl(brand, brainMode);
  const motionLogo = brandAnimatedLogo(brand, brainMode);
  const animatedUrl = motionLogo?.url ?? null;
  const pulsingSrc = usePulsingLogo(still, animatedUrl, motionLogo?.ms ?? null);

  useEffect(() => {
    if (motion === "gif") preloadImage(animatedUrl ?? still);
  }, [motion, animatedUrl, still]);

  const src =
    motion === "pulse" ? pulsingSrc : motion === "gif" ? (animatedUrl ?? still) : still;

  if (!src) return fallback ? <span className="sidebar-logo-fallback" /> : null;
  return <img src={src} alt="" className={className} title={title} draggable={false} />;
}