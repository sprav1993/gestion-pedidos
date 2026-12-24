/*
  Datos de ejemplo de la demo. Se cargan una sola vez, cuando la tabla users está vacía.
  Los usuarios reales se crean desde la aplicación, cada uno con su contraseña.
  password_hash queda vacío: la app lo completa con el hash de Demo:Password. Aquí no van contraseñas.
  Las fechas están en UTC.
*/
INSERT INTO users (username, full_name, role, customer_id, password_hash) VALUES
    ('evaluador', 'Evaluador', 'Customer', 15, ''),
    ('cliente', 'Cliente de prueba', 'Customer', 16, '');

INSERT INTO orders (customer_id, reference, total, status, created_at) VALUES
    (15, 'REF-15001', 52.75, 'Processed', '2026-12-15 15:40:00Z'),
    (15, 'REF-15002', 70.00, 'Processed', '2026-12-16 00:40:00Z'),
    (15, 'REF-15003', 87.25, 'Processed', '2026-12-16 09:40:00Z'),
    (15, 'REF-15004', 104.50, 'Processed', '2026-12-16 18:40:00Z'),
    (15, 'REF-15005', 121.75, 'Processed', '2026-12-17 03:40:00Z'),
    (15, 'REF-15006', 139.00, 'Processed', '2026-12-17 12:40:00Z'),
    (15, 'REF-15007', 156.25, 'Processed', '2026-12-17 21:40:00Z'),
    (15, 'REF-15008', 173.50, 'Processed', '2026-12-18 06:40:00Z'),
    (15, 'REF-15009', 190.75, 'Processed', '2026-12-18 15:40:00Z'),
    (15, 'REF-15010', 208.00, 'Processed', '2026-12-19 00:40:00Z'),
    (15, 'REF-15011', 225.25, 'Processed', '2026-12-19 09:40:00Z'),
    (15, 'REF-15012', 242.50, 'Processed', '2026-12-19 18:40:00Z'),
    (15, 'REF-15013', 259.75, 'Processed', '2026-12-20 03:40:00Z'),
    (15, 'REF-15014', 277.00, 'Processed', '2026-12-20 12:40:00Z'),
    (15, 'REF-15015', 294.25, 'Processed', '2026-12-20 21:40:00Z'),
    (15, 'REF-15016', 311.50, 'Processed', '2026-12-21 06:40:00Z'),
    (15, 'REF-15017', 328.75, 'Processed', '2026-12-21 15:40:00Z'),
    (15, 'REF-15018', 346.00, 'Processed', '2026-12-22 00:40:00Z'),
    (15, 'REF-15019', 363.25, 'Processed', '2026-12-22 09:40:00Z'),
    (15, 'REF-15020', 380.50, 'Processed', '2026-12-22 18:40:00Z'),
    (15, 'REF-15021', 397.75, 'Processed', '2026-12-23 03:40:00Z'),
    (15, 'REF-15022', 415.00, 'Processed', '2026-12-23 12:40:00Z'),
    (15, 'REF-15023', 432.25, 'Processed', '2026-12-23 21:40:00Z'),
    (16, 'REF-16001', 52.75, 'Processed', '2026-12-21 22:15:00Z'),
    (16, 'REF-16002', 70.00, 'Processed', '2026-12-22 07:15:00Z'),
    (16, 'REF-16003', 87.25, 'Processed', '2026-12-22 16:15:00Z');
