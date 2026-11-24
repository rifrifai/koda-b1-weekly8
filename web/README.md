# KodaEWallet Web (Weekly 7)

Frontend React + Tailwind CSS (plugin Vite, tanpa file konfigurasi terpisah).
Warna dan font KodaWallet didefinisikan di `src/index.css` (`@theme`), lalu dipakai sebagai class: `bg-brand`, `text-muted`, `border-line`, dst.
Class yang dipakai berulang (tombol, kartu, input, tabel) dikumpulkan di `src/utils.jsx` (`ui`, `Button`, `Card`, `Field`, `Input`, `Row`).

```bash
npm install
npm run dev        # http://localhost:5173
```

Alamat backend ada di `.env.development` (`VITE_API_URL`, default `http://localhost:5055`).
Port 5173 dikunci (`vite.config.js`) karena harus sama dengan origin CORS di backend.
