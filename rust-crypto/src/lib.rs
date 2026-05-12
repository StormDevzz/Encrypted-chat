use aes_gcm::{
    aead::{Aead, KeyInit, OsRng},
    Aes256Gcm, Nonce,
};
use base64::{engine::general_purpose::STANDARD as BASE64, Engine};
use rand::RngCore;
use std::ffi::{CStr, CString};
use std::os::raw::c_char;

fn generate_key_rs() -> Vec<u8> {
    let mut key = vec![0u8; 32];
    OsRng.fill_bytes(&mut key);
    key
}

fn encrypt_rs(key: &[u8], plaintext: &str) -> Result<String, String> {
    let cipher = Aes256Gcm::new_from_slice(key).map_err(|e| e.to_string())?;
    let mut nonce_bytes = [0u8; 12];
    OsRng.fill_bytes(&mut nonce_bytes);
    let nonce = Nonce::from_slice(&nonce_bytes);
    let ciphertext = cipher
        .encrypt(nonce, plaintext.as_bytes())
        .map_err(|e| e.to_string())?;

    let mut combined = nonce_bytes.to_vec();
    combined.extend_from_slice(&ciphertext);
    Ok(BASE64.encode(&combined))
}

fn decrypt_rs(key: &[u8], encoded: &str) -> Result<String, String> {
    let combined = BASE64.decode(encoded).map_err(|e| e.to_string())?;
    if combined.len() < 12 {
        return Err("invalid data".into());
    }
    let (nonce_bytes, ciphertext) = combined.split_at(12);
    let nonce = Nonce::from_slice(nonce_bytes);
    let cipher = Aes256Gcm::new_from_slice(key).map_err(|e| e.to_string())?;
    let plaintext = cipher
        .decrypt(nonce, ciphertext)
        .map_err(|e| e.to_string())?;
    Ok(String::from_utf8(plaintext).map_err(|e| e.to_string())?)
}

#[no_mangle]
pub extern "C" fn generate_key() -> *mut c_char {
    let key = generate_key_rs();
    let encoded = BASE64.encode(&key);
    CString::new(encoded).unwrap().into_raw()
}

#[no_mangle]
pub extern "C" fn encrypt(key_ptr: *const c_char, plaintext_ptr: *const c_char) -> *mut c_char {
    let key_str = unsafe { CStr::from_ptr(key_ptr) }.to_str().unwrap();
    let plaintext = unsafe { CStr::from_ptr(plaintext_ptr) }.to_str().unwrap();

    let key = BASE64.decode(key_str).unwrap();
    match encrypt_rs(&key, plaintext) {
        Ok(result) => CString::new(result).unwrap().into_raw(),
        Err(e) => CString::new(format!("ERROR:{}", e)).unwrap().into_raw(),
    }
}

#[no_mangle]
pub extern "C" fn decrypt(key_ptr: *const c_char, encoded_ptr: *const c_char) -> *mut c_char {
    let key_str = unsafe { CStr::from_ptr(key_ptr) }.to_str().unwrap();
    let encoded = unsafe { CStr::from_ptr(encoded_ptr) }.to_str().unwrap();

    let key = BASE64.decode(key_str).unwrap();
    match decrypt_rs(&key, encoded) {
        Ok(result) => CString::new(result).unwrap().into_raw(),
        Err(e) => CString::new(format!("ERROR:{}", e)).unwrap().into_raw(),
    }
}

#[no_mangle]
pub extern "C" fn free_string(s: *mut c_char) {
    if !s.is_null() {
        unsafe {
            let _ = CString::from_raw(s);
        }
    }
}
