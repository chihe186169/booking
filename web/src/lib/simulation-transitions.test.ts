import { describe, expect, it } from 'vitest'
import { needsMaintenanceResolved, SIMULATION_TRANSITIONS } from './simulation-transitions'

describe('simulation transitions (§5.5)', () => {
  it('offers MAINTENANCE from every simulatable non-maintenance status', () => {
    for (const from of ['DIRTY', 'CLEANING', 'INSPECTION', 'READY', 'RESERVED'] as const)
      expect(SIMULATION_TRANSITIONS[from]).toContain('MAINTENANCE')
  })

  it('never simulates OCCUPIED or OUT_OF_SERVICE rooms', () => {
    expect(SIMULATION_TRANSITIONS.OCCUPIED).toBeUndefined()
    expect(SIMULATION_TRANSITIONS.OUT_OF_SERVICE).toBeUndefined()
  })

  it('requires maintenanceResolved only for MAINTENANCE → READY', () => {
    expect(needsMaintenanceResolved('MAINTENANCE', 'READY')).toBe(true)
    expect(needsMaintenanceResolved('MAINTENANCE', 'DIRTY')).toBe(false)
    expect(needsMaintenanceResolved('INSPECTION', 'READY')).toBe(false)
  })
})
