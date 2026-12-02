# CiteDesk

CiteDesk is a full-stack AI integration and orchestration project. It brings together a React interface and an ASP.NET Core API to explore streaming conversations, AI function calling, and retrieval-augmented generation (RAG). PDF question answering is one of its capabilities, alongside general chat and tool-enabled agents.

## What it does

- **Streaming chat:** follow AI responses as they arrive and keep a conversation within a session.
- **AI agent and function calling:** the model can choose tools to list and search documents, calculate expressions, and look up the time in a given time zone. Tool calls, results, and responses stream to the interface.
- **Document retrieval:** upload text-based PDFs, ask questions, and see relevant source passages and page numbers. Text is split into chunks, embedded, and stored in Qdrant for retrieval.
- **Integration endpoints:** the API also includes examples for Semantic Kernel plugins, prompting, Azure AI Search, Qdrant, and direct OpenAI chat.

## Technology

- React, Vite, and JavaScript for the web interface
- ASP.NET Core and .NET 10 for the API
- Azure OpenAI for chat and embeddings; OpenAI support for a separate chat endpoint
- Qdrant for vector storage, with Azure AI Search supported by additional endpoints
- Microsoft Semantic Kernel, PdfPig, and server-sent events (SSE)

## Project structure

```text
CiteDesk.Api/   ASP.NET Core API, services, models, and plugins
src/            React application
public/         Frontend static assets
```

## Run locally

### Prerequisites

- .NET 10 SDK and Node.js (a version supported by Vite 8)
- An Azure OpenAI resource with a chat deployment that supports function calling and a 1,536-dimensional embedding deployment
- Qdrant running with its gRPC port accessible on `localhost:6334` for document features
- Optional: Azure AI Search and an OpenAI API key for their respective API endpoints

For example, start Qdrant with Docker:

```bash
docker run -p 6333:6333 -p 6334:6334 qdrant/qdrant
```

### Configure the API

Set the following environment variables in the terminal where you will run the API. Replace the placeholder values with your own credentials and deployment names. Do not commit credentials to Git.

```bash
export AzureOpenAI__Endpoint="https://YOUR-RESOURCE.openai.azure.com/"
export AzureOpenAI__ApiKey="YOUR_AZURE_OPENAI_KEY"
export AzureOpenAI__DeploymentName="YOUR_CHAT_DEPLOYMENT"
export AzureOpenAI__EmbeddingDeploymentName="YOUR_EMBEDDING_DEPLOYMENT"
```

The API defaults to Qdrant at `localhost:6334`. Override `Qdrant__Host`, `Qdrant__Port`, `Qdrant__Https`, and `Qdrant__ApiKey` if needed. To use Azure AI Search endpoints, also set `AzureSearch__Endpoint`, `AzureSearch__ApiKey`, and `AzureSearch__IndexName`. For direct OpenAI chat, set `OpenAI__ApiKey` and optionally `OpenAI__DeploymentName`.

Start the API:

```bash
dotnet restore CiteDesk.Api/CiteDesk.Api.csproj
dotnet run --project CiteDesk.Api/CiteDesk.Api.csproj --launch-profile http
```

The API listens at `http://localhost:5080`. In development, its interactive API reference is available at `/scalar/v1` and its health endpoint at `/health`.

### Start the frontend

In another terminal:

```bash
cp .env.example .env
npm install
npm run dev
```

Open the URL printed by Vite (normally `http://localhost:5173`). The default CORS configuration permits that origin; update `Cors:Origins` in the API configuration if you use another origin. Set `VITE_API_URL` in `.env` if the API runs elsewhere.

## Build

```bash
npm run build
dotnet build CiteDesk.Api/CiteDesk.Api.csproj
```

## Notes

Document metadata and conversation history are held in memory and are reset when the API restarts. The document workflow expects extractable text; scanned PDFs need OCR first. The embedding vector size is currently fixed at 1,536 dimensions. External AI and search services may incur charges, and their credentials should be kept outside source control.
