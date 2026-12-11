"use client";

import { useEffect, useRef } from "react";
import { MediaItem, fileUrl } from "../../lib/api";
import { formatBytes } from "../../lib/format";

type WebView = {
  postMessage?: (message: string) => void;
  addEventListener?: (type: "message", listener: (event: { data: unknown }) => void) => void;
  removeEventListener?: (type: "message", listener: (event: { data: unknown }) => void) => void;
};

type HostAudioDockProps = {
  track: MediaItem;
  hasPrev: boolean;
  hasNext: boolean;
  onPrev: () => void;
  onNext: () => void;
  onClose: () => void;
};

function webview(): WebView | undefined {
  if (typeof window === "undefined") return undefined;
  return (window as unknown as { chrome?: { webview?: WebView } }).chrome?.webview;
}

/** El sonido sigue en la página. Los controles viven en la ventana hija del host. */
export function HostAudioDock({ track, hasPrev, hasNext, onPrev, onNext, onClose }: HostAudioDockProps) {
  const audioRef = useRef<HTMLAudioElement | null>(null);
  const sent = useRef(0);

  const publish = (audio: HTMLAudioElement, force = false) => {
    const now = audio.currentTime;
    if (!force && Math.abs(now - sent.current) < 0.25) return;
    sent.current = now;
    const duration = audio.duration || 0;
    webview()?.postMessage?.(
      JSON.stringify({
        type: "player",
        open: true,
        name: track.name,
        detail: `${track.extension.replace(/^\./, "").toUpperCase()} · ${formatBytes(track.sizeBytes)}`,
        playing: !audio.paused,
        progress: duration > 0 ? (now / duration) * 1000 : 0,
        hasPrev,
        hasNext
      })
    );
  };

  useEffect(() => {
    const host = webview();
    if (!host?.addEventListener) return;
    const onMessage = (event: { data: unknown }) => {
      const payload = typeof event.data === "string" ? safeJson(event.data) : event.data;
      if (!payload || typeof payload !== "object" || (payload as { type?: string }).type !== "player-command") return;
      const command = String((payload as { command?: string }).command ?? "");
      const audio = audioRef.current;
      if (command === "toggle" && audio) {
        if (audio.paused) void audio.play();
        else audio.pause();
      } else if (command === "prev") onPrev();
      else if (command === "next") onNext();
      else if (command === "close") onClose();
      else if (command.startsWith("seek:") && audio && audio.duration > 0) {
        const ratio = Number(command.slice(5));
        if (Number.isFinite(ratio)) audio.currentTime = (ratio / 1000) * audio.duration;
      }
    };
    host.addEventListener("message", onMessage);
    return () => host.removeEventListener?.("message", onMessage);
  }, [onClose, onNext, onPrev]);

  useEffect(() => {
    return () => {
      webview()?.postMessage?.(JSON.stringify({ type: "player", open: false }));
    };
  }, []);

  return (
    <audio
      key={track.path}
      ref={audioRef}
      src={fileUrl(track.path)}
      preload="metadata"
      autoPlay
      onPlay={(e) => publish(e.currentTarget, true)}
      onPause={(e) => publish(e.currentTarget, true)}
      onLoadedMetadata={(e) => publish(e.currentTarget, true)}
      onTimeUpdate={(e) => publish(e.currentTarget)}
      onEnded={() => (hasNext ? onNext() : onClose())}
    />
  );
}

function safeJson(raw: string): unknown {
  try {
    return JSON.parse(raw);
  } catch {
    return null;
  }
}
