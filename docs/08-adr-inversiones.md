# 08 — ADR: seguimiento de inversiones personales

> Estado: aceptado · 2026-12-28

## Contexto

En el MVP una aportación a inversión se registra como gasto normal con la categoría `Inversión`, sin seguimiento de cartera. El backlog pide poder comparar **aportado** frente a **valor actual** solo en ledgers personales.

## Decisión

- Se añaden dos entidades:
  - `Investment`: `Id`, `LedgerId`, `Kind` (`Fund`/`Stock`/`Deposit`/`Crypto`/`Pension`/`Other`), `Name`, `CreatedAt`.
  - `InvestmentValuation`: `Id`, `InvestmentId`, `Date`, `ValueCents`, `CreatedAt`.
- Solo se permiten inversiones en ledgers `Personal` y `Demo`; se rechazan las conjuntas.
- **Aportado** de un ledger = suma de gastos normales (importe negativo) cuya categoría sea `Inversión` en ese ledger. No se crea una contabilidad paralela ni se duplican importes.
- **Valor actual** de una inversión = su última valoración por fecha (desempate por `CreatedAt`). El valor actual del ledger es la suma de las últimas valoraciones de sus inversiones.
- **Diferencia** = valor actual − aportado.
- Las valoraciones son manuales y no pueden ser futuras ni negativas.
- Las inversiones siguen al ledger: si se borra el perfil/ledger, se eliminan por cascada. El backup completo, la exportación JSON y el reset demo las incluyen.
- No hay enlace entre una transacción concreta y una inversión concreta en esta fase; el aportado es agregado por ledger y categoría.

## Consecuencias

- No altera el dashboard ni el patrimonio del MVP: el seguimiento vive en `/investments` y no hay doble conteo con los gastos.
- Para aportar a una inversión concreta se sigue usando el movimiento de gasto con categoría `Inversión`; para actualizar el valor se registra una valoración.
- El seguimiento de rentabilidad por operación, precios automáticos o importación CSV de inversiones queda para fases posteriores.
