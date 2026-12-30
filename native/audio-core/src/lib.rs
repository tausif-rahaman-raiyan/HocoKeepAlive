//! Small native policy core for the Windows audio coordinator.
//! Device enumeration and WASAPI/NAudio handles remain owned by the Windows UI layer.

/// Returns 1 when the keep-alive output must yield to an active microphone/call.
#[no_mangle]
pub extern "C" fn hoco_should_yield_to_capture(
    call_protection_enabled: u8,
    capture_active: u8,
) -> u8 {
    u8::from(call_protection_enabled != 0 && capture_active != 0)
}

/// Returns ABI version for compatibility checks.
#[no_mangle]
pub extern "C" fn hoco_audio_core_abi_version() -> u32 {
    1
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn yields_only_when_protection_and_capture_are_active() {
        assert_eq!(hoco_should_yield_to_capture(1, 1), 1);
        assert_eq!(hoco_should_yield_to_capture(0, 1), 0);
        assert_eq!(hoco_should_yield_to_capture(1, 0), 0);
        assert_eq!(hoco_should_yield_to_capture(0, 0), 0);
    }
}
