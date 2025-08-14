import React, { useEffect, useRef, useState } from "react";

type AutocompleteSelectProps<T> = {
  value: T | null;
  onChange: (next: T | null) => void;
  fetchOptions: (query: string) => Promise<T[]>;
  getOptionLabel: (opt: T) => string;
  getOptionValue: (opt: T) => string | number;
  placeholder?: string;
  label?: string;
  disabled?: boolean;
  noResultsText?: string;
  required?: boolean;
  className?: string;
  width?: number | string; 
};

function useDebouncedValue<T>(value: T, delayMs: number) {
  const [v, setV] = useState(value);
  useEffect(() => {
    const id = setTimeout(() => setV(value), delayMs);
    return () => clearTimeout(id);
  }, [value, delayMs]);
  return v;
}

function highlight(label: string, query: string) {
  if (!query) return label;
  const i = label.toLowerCase().indexOf(query.toLowerCase());
  if (i === -1) return label;
  return (
    <>
      {label.slice(0, i)}
      <mark className="bg-base-300 text-primary rounded px-0.5">{label.slice(i, i + query.length)}</mark>
      {label.slice(i + query.length)}
    </>
  );
}

export default function AutocompleteSelect<T>(props: AutocompleteSelectProps<T>) {
  const {
    value, onChange, fetchOptions, getOptionLabel, getOptionValue,
    placeholder = "Почніть вводити…", label, disabled, noResultsText = "Нічого не знайдено",
    required, className = "",
  } = props;

  const [open, setOpen] = useState(false);
  const [query, setQuery] = useState<string>(() => (value ? getOptionLabel(value) : ""));
  const [options, setOptions] = useState<T[]>([]);
  const [loading, setLoading] = useState(false);
  const [hi, setHi] = useState(-1);

  const debounced = useDebouncedValue(query, 300);
  const rootRef = useRef<HTMLDivElement>(null);
  const inputRef = useRef<HTMLInputElement>(null);

   useEffect(() => {setQuery(value ? getOptionLabel(value) : "");}, [value, getOptionLabel]);

  useEffect(() => {
    let cancelled = false;
    (async () => {
      setLoading(true);
      try {
        const list = await fetchOptions(debounced.trim());
        if (!cancelled) setOptions(list);
      } catch { 
        if (!cancelled) setOptions([]); }
      finally {
        if (!cancelled) setLoading(false); }
    })();
    return () => { cancelled = true; };
  }, [debounced, fetchOptions]);

  useEffect(() => {
    const onDoc = (e: MouseEvent) => {
      if (!rootRef.current) return;
      if (!rootRef.current.contains(e.target as Node)) {
        setOpen(false);
        setQuery(value ? getOptionLabel(value) : "");
      }
    };
    document.addEventListener("mousedown", onDoc);
    return () => document.removeEventListener("mousedown", onDoc);
  }, [value, getOptionLabel]);

  const pick = (opt: T) => {
    onChange(opt);
    setQuery(getOptionLabel(opt));
    setOpen(false);
    inputRef.current?.focus();
  };

  return (
    <div ref={rootRef} className={`form-control w-full ${className}`}>
      {label && (
        <label className="label">
          <span className="label-text">{label}{required ? "*" : ""}</span>
        </label>
      )}
      <div className="relative">
        <input
          ref={inputRef}
          type="text"
          className="input input-bordered w-full pr-10"
          placeholder={placeholder}
          disabled={disabled}
          value={query}
          onChange={(e) => { setQuery(e.target.value); setOpen(true); setHi(-1); }}
          onFocus={() => { setOpen(true); setHi(-1); }}
          onKeyDown={(e) => {
            if (!open && (e.key === "ArrowDown" || e.key === "ArrowUp")) { setOpen(true); return; }
            if (!open) return;
            if (e.key === "ArrowDown") { e.preventDefault(); setHi((i) => Math.min(i + 1, options.length - 1)); }
            if (e.key === "ArrowUp")   { e.preventDefault(); setHi((i) => Math.max(i - 1, 0)); }
            if (e.key === "Enter" && hi >= 0) { e.preventDefault(); pick(options[hi]); }
            if (e.key === "Escape") { e.preventDefault(); setOpen(false); if (value) setQuery(getOptionLabel(value)); }
          }}
          role="combobox"
          aria-expanded={open}
          aria-autocomplete="list"
        />
        {query && (
          <button
            type="button"
            className="btn btn-ghost btn-xs absolute right-2 top-1/2 -translate-y-1/2"
            onClick={() => { onChange(null); setQuery(""); setOpen(true); setHi(-1); }}
            aria-label="Очистити"
          >
            ✕
          </button>
        )}
        {open && (
          <div className="absolute z-50 mt-1 w-full rounded-box border border-base-300 bg-base-100 shadow-lg">
            {loading ? (
              <div className="p-3 text-sm opacity-70">Завантаження…</div>
            ) : options.length === 0 ? (
              <div className="p-3 text-sm opacity-70">{noResultsText}</div>
            ) : (
              <ul className="max-h-60 overflow-auto py-1" role="listbox">
                {options.map((opt, idx) => {
                  const active = idx === hi;
                    const selected = !!value && getOptionValue(value) === getOptionValue(opt);
                    const label = getOptionLabel(opt);

                    return (
                    <li
                        key={String(getOptionValue(opt))}
                        role="option"
                        aria-selected={selected}
                        className={`px-3 py-2 text-sm cursor-pointer ${active ? "bg-base-200" : ""} ${selected ? "font-semibold" : ""}`}
                        onMouseEnter={() => setHi(idx)}
                        onMouseDown={(e) => e.preventDefault()}
                        onClick={() => pick(opt)}
                    >
                        {highlight(label, query)}
                    </li>
                    );
                })}
              </ul>
            )}
          </div>
        )}
      </div>
    </div>
  );
}
