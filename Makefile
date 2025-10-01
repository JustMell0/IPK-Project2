.PHONY: all build

all: ipk25chat-client

ipk25chat-client:
	rm -f ./ipk25chat-server
	dotnet publish ipk25chat-client.csproj -r linux-x64 -c Release -o . -p:PublishSingleFile=true --self-contained true
