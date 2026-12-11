"use client";

import { useEffect } from "react";
import { Copy, FolderOpen } from "lucide-react";
import { MediaItem, copyImageOrPath, revealInFolder } from "../../lib/api";

type MediaContextMenuProps = {
  x: number;
  y: number;
  item: MediaItem;
  onClose: () => void;
  onCopied: (label: string) => void;
};

export function MediaContextMenu({ x, y, item, onClose, onCopied }: MediaContextMenuProps) {
  useEffect(() => {
    const close = () => onClose();
    const onKey = (event: KeyboardEvent) => {
      if (event.key === "Escape") onClose();
    };
    window.addEventListener("pointerdown", close);
    window.addEventListener("keydown", onKey);
    return () => {
      window.removeEventListener("pointerdown", close);
      window.removeEventListener("keydown", onKey);
    };
  }, [onClose]);

  const left = Math.min(x, window.innerWidth - 220);
  const top = Math.min(y, window.innerHeight - 120);

  return (
    <div
      className="media-context"
      style={{ left, top }}
      role="menu"
      onPointerDown={(event) => event.stopPropagation()}
      onClick={(event) => event.stopPropagation()}
    >
      <button
        type="button"
        role="menuitem"
        onClick={() => {
          void copyImageOrPath(item.path).then((kind) => onCopied(kind === "image" ? "Imagen copiada" : "Ruta copiada"));
          onClose();
        }}
      >
        <Copy size={14} />
        {item.kind === "image" ? "Copiar imagen" : "Copiar ruta"}
      </button>
      <button
        type="button"
        role="menuitem"
        onClick={() => {
          if (!revealInFolder(item.path)) {
            void navigator.clipboard.writeText(item.path);
            onCopied("No hay Explorador acá. Copié la ruta.");
          }
          onClose();
        }}
      >
        <FolderOpen size={14} />
        Abrir ubicación
      </button>
    </div>
  );
}
