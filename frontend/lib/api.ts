/**
 * Contrato HTTP con el núcleo. El front no lee el disco: la lista, la
 * miniatura y el archivo salen de acá.
 *
 * `catalogParams` es el filtro compartido por la página de archivos y el
 * resumen. El resumen le saca el orden, que no cambia los conteos.
 */

export type AppUpdateInfo = {
  current: string;
  latest: string | null;
  updateAvailable: boolean;
  downloadUrl: string | null;
  assetName: string | null;
  releaseNotesUrl: string | null;
  message: string;
};

export type Brand = {
  id: string;
  productName: string;
  windowTitle: string;
  preloadTitle: string;
  logoUrl: string;
  logoManualUrl: string;
  logoBrainUrl: string;
  logoManualAnimatedUrl?: string | null;
  logoManualAnimatedMs?: number | null;
  logoBrainAnimatedUrl?: string | null;
  logoBrainAnimatedMs?: number | null;
};

export type BrainStatus = {
  phase: string;
  indexReady: boolean;
  embedderReady: boolean;
  modelId: string | null;
  indexedVectors: number;
  modelInstallPhase: string;
  message: string;
};

export type BrainSearchHit = {
  path: string;
  score: number;
};

export type BrainSearchResponse = {
  query: string;
  phase: string;
  indexReady: boolean;
  embedderReady: boolean;
  results: BrainSearchHit[];
  message: string;
};

export type BrainBundleOption = {
  id: string;
  label: string;
  dimensions: number;
  installed: boolean;
};

export type BrainProviderOption = {
  id: string;
  label: string;
  implemented: boolean;
  setupHint: string;
};

export type BrainProviderPrefs = {
  providerId: string;
  modelId: string;
};

export type BrainSettingsView = {
  schemaVersion: number;
  embedder: "local" | "provider" | string;
  localBundleId: string;
  provider: BrainProviderPrefs | null;
  providerKeyConfigured: boolean;
  providerKeyStoredOnDisk: boolean;
  providerImplemented: boolean;
  availableBundles: BrainBundleOption[];
  providerOptions: BrainProviderOption[];
};

export type BrainSettingsPatch = {
  embedder?: "local" | "provider" | string;
  localBundleId?: string;
  provider?: BrainProviderPrefs | null;
  /** Solo escritura: nunca vuelve en GET. */
  providerApiKey?: string;
  clearProviderApiKey?: boolean;
};

export type RootEntry = {
  name: string;
  path: string;
  kind: string;
};

export type BreadcrumbEntry = {
  name: string;
  path: string;
};

export type FolderEntry = {
  name: string;
  path: string;
  modifiedUtc: string;
};

export type MediaKind = "image" | "video" | "audio";

export type MediaItem = {
  id?: number;
  name: string;
  path: string;
  folder?: string;
  relativePath?: string;
  extension: string;
  kind: MediaKind;
  sizeBytes: number;
  modifiedUtc: string;
  libraryId?: number | null;
};

export type FolderSummary = {
  totalCount: number;
  imageCount: number;
  videoCount: number;
  audioCount: number;
  totalBytes: number;
  /** En esta carpeta y subcarpetas (sin aplanar listado). Igual que lo de arriba si recursive=true. */
  treeTotalCount: number;
  treeImageCount: number;
  treeVideoCount: number;
  treeAudioCount: number;
  treeTotalBytes: number;
};

export type FolderListing = {
  path: string;
  name: string;
  parentPath: string | null;
  breadcrumbs: BreadcrumbEntry[];
  folders: FolderEntry[];
  files: MediaItem[];
  summary: FolderSummary;
};

export type LibraryStatus = "idle" | "queued" | "scanning" | "missing" | "error";

export type LibraryInfo = {
  id: number;
  path: string;
  name: string;
  addedUtc: string;
  lastScanUtc: string | null;
  fileCount: number;
  totalBytes: number;
  status: LibraryStatus;
  scannedCount: number;
  error: string | null;
};

export type CollectionInfo = {
  id: number;
  name: string;
  itemCount: number;
  coverPath: string | null;
  createdUtc: string;
  updatedUtc: string;
};

export type CatalogPage = {
  total: number;
  offset: number;
  items: MediaItem[];
};

export type TimelineBucket = {
  year: number;
  month: number;
  count: number;
};

export type CatalogSummary = {
  totalCount: number;
  totalBytes: number;
  kinds: { image: number; video: number; audio: number };
  extensions: { extension: string; count: number }[];
  timeline: TimelineBucket[];
  /** Solo carpeta sin recursive: totales en el árbol para las pestañas. */
  treeKinds?: { image: number; video: number; audio: number };
  treeTotalBytes?: number;
};

export type SortKey = "date" | "name" | "size" | "type";

export type DateRange = {
  from: number;
  to: number;
  label: string;
};

export type Filters = {
  kind: "all" | MediaKind;
  extensions: string[];
  search: string;
  range: DateRange | null;
  sort: SortKey;
  desc: boolean;
};

export type View =
  | { type: "all" }
  | { type: "library"; id: number }
  | { type: "collection"; id: number }
  | { type: "folder"; path: string };

export const API_URL = process.env.NEXT_PUBLIC_API_URL ?? "http://127.0.0.1:5080";

export class ApiError extends Error {
  constructor(message: string, readonly status: number, readonly code?: string) {
    super(message);
  }
}

function companionToken(): string | undefined {
  if (typeof window === "undefined") return undefined;
  const value = (window as unknown as { __COMPANION_TOKEN?: string }).__COMPANION_TOKEN;
  return value && value.length > 0 ? value : undefined;
}

function authHeaders(extra?: HeadersInit): Headers {
  const headers = new Headers(extra);
  const token = companionToken();
  if (token) headers.set("Authorization", `Bearer ${token}`);
  return headers;
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const headers = authHeaders(init?.headers);
  if (init?.body && !headers.has("Content-Type")) headers.set("Content-Type", "application/json");
  const response = await fetch(`${API_URL}${path}`, {
    ...init,
    headers
  });

  if (!response.ok) {
    let message = `El núcleo respondió ${response.status}.`;
    let code: string | undefined;
    try {
      const payload = (await response.json()) as { error?: string; code?: string };
      if (payload?.error) message = payload.error;
      if (payload?.code) code = payload.code;
    } catch {
      // The body was not JSON; keep the status message.
    }
    throw new ApiError(message, response.status, code);
  }

  if (response.status === 204) return undefined as T;
  return (await response.json()) as T;
}

const json = (body: unknown): RequestInit => ({ body: JSON.stringify(body) });

export const api = {
  brand: (signal?: AbortSignal) => request<Brand>("/brand", { signal }),

  appUpdate: (signal?: AbortSignal) => request<AppUpdateInfo>("/app/update", { signal }),

  downloadAppUpdate: () => request<{ started: boolean }>("/app/update/download", { method: "POST" }),

  approveNetwork: (host: string) =>
    request<{ approved: boolean }>("/network/approve", { method: "POST", ...json({ host }) }),

  roots: async (signal?: AbortSignal) =>
    (await request<{ roots: RootEntry[] }>("/roots", { signal })).roots ?? [],

  folder: (path: string, filters: Pick<Filters, "kind" | "search" | "sort" | "desc">, recursive: boolean, signal?: AbortSignal) => {
    const params = new URLSearchParams({ path, sort: filters.sort, desc: String(filters.desc) });
    if (filters.kind !== "all") params.set("kind", filters.kind);
    if (filters.search.trim()) params.set("search", filters.search.trim());
    if (recursive) params.set("recursive", "true");
    return request<FolderListing>(`/folders?${params}`, { signal });
  },

  libraries: (signal?: AbortSignal) =>
    request<{ libraries: LibraryInfo[]; scanning: boolean }>("/libraries", { signal }),

  addLibrary: (path: string, confirm = false) =>
    request<{ library: LibraryInfo; absorbedLibraryIds: number[] }>("/libraries", {
      method: "POST",
      ...json({ path, confirm })
    }),

  rescanLibrary: (id: number) => request<LibraryInfo>(`/libraries/${id}/scan`, { method: "POST" }),

  removeLibrary: (id: number) => request<void>(`/libraries/${id}`, { method: "DELETE" }),

  catalogPage: (params: URLSearchParams, offset: number, limit: number, signal?: AbortSignal) => {
    const query = new URLSearchParams(params);
    query.set("offset", String(offset));
    query.set("limit", String(limit));
    return request<CatalogPage>(`/catalog/files?${query}`, { signal });
  },

  catalogSummary: (params: URLSearchParams, signal?: AbortSignal) =>
    request<CatalogSummary>(`/catalog/summary?${params}`, { signal }),

  collections: async (signal?: AbortSignal) =>
    (await request<{ collections: CollectionInfo[] }>("/collections", { signal })).collections ?? [],

  createCollection: (name: string) =>
    request<CollectionInfo>("/collections", { method: "POST", ...json({ name }) }),

  renameCollection: (id: number, name: string) =>
    request<CollectionInfo>(`/collections/${id}`, { method: "PATCH", ...json({ name }) }),

  deleteCollection: (id: number) => request<void>(`/collections/${id}`, { method: "DELETE" }),

  addToCollection: (id: number, paths: string[]) =>
    request<{ added: number; collection: CollectionInfo }>(`/collections/${id}/items`, { method: "POST", ...json({ paths }) }),

  removeFromCollection: (id: number, paths: string[]) =>
    request<{ removed: number; collection: CollectionInfo }>(`/collections/${id}/items/remove`, { method: "POST", ...json({ paths }) }),

  brainStatus: (signal?: AbortSignal) => request<BrainStatus>("/brain/status", { signal }),

  brainSearch: (query: string, limit = 48, signal?: AbortSignal) => {
    const params = new URLSearchParams({ q: query.trim(), limit: String(limit) });
    return request<BrainSearchResponse>(`/brain/search?${params}`, { signal });
  },

  brainSettings: (signal?: AbortSignal) => request<BrainSettingsView>("/brain/settings", { signal }),

  updateBrainSettings: (patch: BrainSettingsPatch) =>
    request<BrainSettingsView>("/brain/settings", { method: "PUT", ...json(patch) })
};

export function catalogParams(view: View, filters: Filters): URLSearchParams {
  const params = new URLSearchParams();
  if (view.type === "library") params.set("library", String(view.id));
  if (view.type === "collection") params.set("collection", String(view.id));
  if (filters.kind !== "all") params.set("kind", filters.kind);
  if (filters.extensions.length > 0) params.set("ext", filters.extensions.join(","));
  if (filters.search.trim()) params.set("search", filters.search.trim());
  if (filters.range) {
    params.set("from", String(filters.range.from));
    params.set("to", String(filters.range.to));
  }
  params.set("sort", filters.sort);
  params.set("desc", String(filters.desc));
  return params;
}

export function thumbUrl(path: string, size = 320): string {
  return `${API_URL}/thumb?${new URLSearchParams({ path, size: String(size) })}`;
}

export function fileUrl(path: string): string {
  return `${API_URL}/file?${new URLSearchParams({ path })}`;
}

export function uncHost(path: string): string | null {
  const normalized = path.trim().replace(/\//g, "\\");
  if (!normalized.startsWith("\\\\")) return null;
  const parts = normalized.split("\\").filter(Boolean);
  return parts[0] ?? null;
}

function webviewBridge(): { postMessage?: (message: string) => void } | undefined {
  return (window as unknown as { chrome?: { webview?: { postMessage?: (message: string) => void } } }).chrome?.webview;
}

/** Muestra el archivo en el Explorador de Windows. */
export function revealInFolder(path: string): boolean {
  const bridge = webviewBridge();
  if (!bridge?.postMessage) return false;
  bridge.postMessage(JSON.stringify({ type: "reveal-file", path }));
  return true;
}

/** Copia la imagen al portapapeles. Si el sistema no acepta el formato, copia la ruta. */
export async function copyImageOrPath(path: string): Promise<"image" | "path"> {
  try {
    const response = await fetch(fileUrl(path), { headers: authHeaders() });
    if (!response.ok) throw new Error("no");
    const blob = await response.blob();
    const type = blob.type.startsWith("image/") ? blob.type : "image/png";
    if (navigator.clipboard && "ClipboardItem" in window) {
      await navigator.clipboard.write([new ClipboardItem({ [type]: blob })]);
      return "image";
    }
  } catch {
    // El portapapeles de imágenes no está en todos los hosts; la ruta sí.
  }
  await navigator.clipboard.writeText(path);
  return "path";
}

/** Abre el archivo con el programa de Windows, o en el navegador de desarrollo sin navegar al origen del API. */
export async function openOriginal(path: string): Promise<void> {
  const bridge = webviewBridge();
  if (bridge?.postMessage) {
    bridge.postMessage(JSON.stringify({ type: "open-file", path }));
    return;
  }

  const response = await fetch(fileUrl(path), { headers: authHeaders() });
  if (!response.ok) throw new ApiError("No se pudo abrir el archivo.", response.status);
  const blob = await response.blob();
  const url = URL.createObjectURL(blob);
  window.open(url, "_blank", "noopener,noreferrer");
}

export function brandLogoUrl(brand: Brand | null, brainMode = false): string | null {
  if (!brand) return null;
  const path = brainMode
    ? (brand.logoBrainUrl ?? brand.logoUrl)
    : (brand.logoManualUrl ?? brand.logoUrl);
  return `${API_URL}${path}`;
}

/** GIF de una sola pasada. Null si esta marca no lo trae. */
export function brandAnimatedLogo(brand: Brand | null, brainMode = false): { url: string; ms: number } | null {
  if (!brand) return null;
  const path = brainMode ? brand.logoBrainAnimatedUrl : brand.logoManualAnimatedUrl;
  const ms = brainMode ? brand.logoBrainAnimatedMs : brand.logoManualAnimatedMs;
  if (!path || !ms || ms <= 0) return null;
  return { url: `${API_URL}${path}`, ms };
}
