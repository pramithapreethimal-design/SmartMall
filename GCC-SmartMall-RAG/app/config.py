
import os
from dotenv import load_dotenv

load_dotenv()


class Settings:

    # OpenAI
    OPENAI_API_KEY = os.getenv("OPENAI_API_KEY")

    OPENAI_CHAT_MODEL = os.getenv(
        "OPENAI_CHAT_MODEL",
        "gpt-6.1-terra"
    )

    OPENAI_EMBEDDING_MODEL = os.getenv(
        "OPENAI_EMBEDDING_MODEL",
        "text-embedding-3-small"
    )

    # Pinecone
    PINECONE_API_KEY = os.getenv("PINECONE_API_KEY")

    PINECONE_INDEX_NAME = os.getenv(
        "PINECONE_INDEX_NAME",
        "gcc-smartmall-knowledge"
    )

    # Supabase PostgreSQL
    SUPABASE_DB_HOST = os.getenv("SUPABASE_DB_HOST")
    SUPABASE_DB_PORT = os.getenv("SUPABASE_DB_PORT", "5432")
    SUPABASE_DB_NAME = os.getenv("SUPABASE_DB_NAME", "postgres")
    SUPABASE_DB_USER = os.getenv("SUPABASE_DB_USER")
    SUPABASE_DB_PASSWORD = os.getenv("SUPABASE_DB_PASSWORD")


settings = Settings()
