#!/usr/bin/env bash
set -e
. "$HOME/.cargo/env"

cd "$(dirname "$0")"

echo "=== Building Rust crypto library ==="
cd rust-crypto
cargo build --release
cd ..

echo "=== Copying .so to chat-app ==="
cp rust-crypto/target/release/librust_crypto.so chat-app/

echo "=== Building C# chat app ==="
dotnet publish chat-app -c Release -o chat-app/publish --self-contained false

echo "=== Done ==="
echo ""
echo "Run server:  dotnet chat-app/publish/ChatApp.dll  (then choose [1])"
echo "Run client:  dotnet chat-app/publish/ChatApp.dll  (then choose [2])"
